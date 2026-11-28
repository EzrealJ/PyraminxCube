using Microsoft.AspNetCore.Mvc;
using PyraminxCube.AuditLog.Core.Models;
using PyraminxCube.AuditLog.Core.Services;
using PyraminxCube.Rbac.AspNetCore.Authorization;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// 操作日志查询控制器
/// </summary>
public class AuditLogsController : BaseController
{
    private readonly IOperationLogService _operationLogService;

    public AuditLogsController(IOperationLogService operationLogService)
    {
        _operationLogService = operationLogService;
    }

    /// <summary>
    /// 分页查询操作日志
    /// </summary>
    [HttpGet]
    [ApiPermission("rbac:audit-logs:list")]
    public async Task<ActionResult> GetList(
        [FromQuery] string? module,
        [FromQuery] string? action,
        [FromQuery] string? username,
        [FromQuery] DateTime? startTime,
        [FromQuery] DateTime? endTime,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20)
    {
        var page = await _operationLogService.GetPageAsync(new OperationLogQuery
        {
            TenantId = CurrentTenantId,
            Module = module,
            Action = action,
            Username = username,
            StartTime = startTime,
            EndTime = endTime,
            PageIndex = pageIndex,
            PageSize = pageSize
        });

        return Success(page);
    }

    /// <summary>
    /// 获取操作日志详情（含前后数据与 User-Agent）
    /// </summary>
    [HttpGet("{id}")]
    [ApiPermission("rbac:audit-logs:detail")]
    public async Task<ActionResult> GetDetail(long id)
    {
        var detail = await _operationLogService.GetDetailAsync(CurrentTenantId, id);
        if (detail == null)
        {
            return Fail("日志不存在");
        }

        return Success(detail);
    }
}
