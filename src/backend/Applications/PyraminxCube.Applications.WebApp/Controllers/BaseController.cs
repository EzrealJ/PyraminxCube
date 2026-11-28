using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PyraminxCube.AuditLog.Core.Models;
using PyraminxCube.AuditLog.Core.Services;
using PyraminxCube.Web.Abstractions;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// 基础控制器
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize]
public abstract class BaseController : ControllerBase
{
    private static readonly JsonSerializerOptions AuditJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// 记录操作审计日志（调用方保证只在业务操作成功后调用；序列化等外围异常不影响业务响应）
    /// </summary>
    protected async Task WriteAuditAsync(
        IOperationLogService logService,
        string module,
        string action,
        long targetId,
        string? targetName = null,
        object? afterData = null,
        object? beforeData = null)
    {
        try
        {
            await logService.LogAsync(new OperationLogEntry
            {
                UserId = long.TryParse(User.FindFirst(JwtClaimNames.UserId)?.Value, out var userId) ? userId : 0,
                Username = User.FindFirst(JwtClaimNames.Username)?.Value ?? string.Empty,
                Module = module,
                Action = action,
                TargetType = module,
                TargetId = targetId,
                TargetName = targetName,
                BeforeData = SerializeAuditData(beforeData),
                AfterData = SerializeAuditData(afterData),
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            }, CurrentTenantId);
        }
        catch
        {
            // 审计写入绝不应影响业务响应（服务内部已兜底，此处防序列化等外围异常）
        }
    }

    private static string? SerializeAuditData(object? data)
        => data == null ? null : JsonSerializer.Serialize(data, AuditJsonOptions);

    /// <summary>
    /// 返回成功响应
    /// </summary>
    protected ActionResult Success<T>(T? data = default, string? message = null)
    {
        var response = ApiResponse<T>.Ok(data, message);
        return Ok(response);
    }

    /// <summary>
    /// 返回成功响应（无数据）
    /// </summary>
    protected ActionResult Success(string? message = null)
    {
        var response = ApiResponse.Ok(message);
        return Ok(response);
    }

    /// <summary>
    /// 返回失败响应
    /// </summary>
    protected ActionResult Fail<T>(string message, string? errorCode = null)
    {
        var response = ApiResponse<T>.Fail(message, errorCode);
        return BadRequest(response);
    }

    /// <summary>
    /// 返回失败响应（无数据）
    /// </summary>
    protected ActionResult Fail(string message, string? errorCode = null)
    {
        var response = ApiResponse.Fail(message, errorCode);
        return BadRequest(response);
    }

    /// <summary>
    /// 返回分页响应
    /// </summary>
    protected ActionResult Paged<T>(List<T> items, long totalCount, int pageIndex, int pageSize)
    {
        var pagedData = new PagedResponse<T>
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
        var response = ApiResponse<PagedResponse<T>>.Ok(pagedData);
        return Ok(response);
    }

    /// <summary>
    /// 从 Core.Models.Dto.PagedResult 转换为 PagedResponse
    /// </summary>
    protected ActionResult Paged<T>(PyraminxCube.Rbac.Core.Models.Dto.PagedResult<T> result)
        => Paged(result.Items, result.TotalCount, result.PageIndex, result.PageSize);

    /// <summary>
    /// 租户选择请求头（仅对匿名端点生效，如登录；已认证请求一律以令牌 tenant_id claim 为准）
    /// </summary>
    protected const string TenantHeaderName = "X-Tenant-Id";

    /// <summary>
    /// 获取当前租户ID。
    /// <para>已认证请求：一律取令牌的 tenant_id claim，携带不一致的 X-Tenant-Id 请求头时直接拒绝（403），
    /// 防止已认证用户篡改请求头读写其他租户数据。</para>
    /// <para>匿名请求（如登录）：允许通过 X-Tenant-Id 选择租户（认证前唯一可用的租户指定方式），默认租户 1。</para>
    /// </summary>
    protected long CurrentTenantId
    {
        get
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                // 与 JwtTokenService 签发、HttpContextCurrentUser 解析的 claim 名称保持一致
                var tenantClaim = User.FindFirst("tenant_id")?.Value
                    ?? User.FindFirst("tid")?.Value;

                if (long.TryParse(tenantClaim, out var tokenTenantId))
                {
                    // 防御性校验：请求头租户与令牌租户不一致时拒绝，而非静默忽略
                    if (Request.Headers.TryGetValue(TenantHeaderName, out var headerValue)
                        && long.TryParse(headerValue, out var headerTenantId)
                        && headerTenantId != tokenTenantId)
                    {
                        throw new ForbiddenException("X-Tenant-Id 请求头与访问令牌的租户不一致，禁止跨租户访问");
                    }

                    return tokenTenantId;
                }

                // 令牌缺失租户 claim 时回退默认租户 1（与 HttpContextCurrentUser 行为一致）
                return 1;
            }

            // 匿名端点：请求头选择租户，默认租户 1
            if (Request.Headers.TryGetValue(TenantHeaderName, out var anonymousHeaderValue)
                && long.TryParse(anonymousHeaderValue, out var anonymousTenantId))
            {
                return anonymousTenantId;
            }

            return 1;
        }
    }
}
