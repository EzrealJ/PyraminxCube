using Microsoft.AspNetCore.Mvc;
using PyraminxCube.AuditLog.Core.Services;
using PyraminxCube.Ideas.Core.Models;
using PyraminxCube.Ideas.Core.Services;
using PyraminxCube.Rbac.AspNetCore.Authorization;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// 点子库控制器
/// </summary>
public class IdeasController : BaseController
{
    private readonly IIdeaService _ideaService;
    private readonly IOperationLogService _operationLogService;

    public IdeasController(IIdeaService ideaService, IOperationLogService operationLogService)
    {
        _ideaService = ideaService;
        _operationLogService = operationLogService;
    }

    /// <summary>
    /// 分页查询点子
    /// </summary>
    [HttpGet]
    [ApiPermission("rbac:ideas:list")]
    public async Task<ActionResult> GetList(
        [FromQuery] string? keyword,
        [FromQuery] string? tag,
        [FromQuery] int? status,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20)
    {
        var page = await _ideaService.GetPagedListAsync(new IdeaQuery
        {
            TenantId = CurrentTenantId,
            Keyword = keyword,
            Tag = tag,
            Status = status,
            PageIndex = pageIndex,
            PageSize = pageSize
        });

        return Success(page);
    }

    /// <summary>
    /// 获取点子详情
    /// </summary>
    [HttpGet("{id}")]
    [ApiPermission("rbac:ideas:detail")]
    public async Task<ActionResult> GetDetail(long id)
    {
        var detail = await _ideaService.GetByIdAsync(CurrentTenantId, id);
        if (detail == null)
        {
            return Fail("点子不存在");
        }

        return Success(detail);
    }

    /// <summary>
    /// 创建点子
    /// </summary>
    [HttpPost]
    [ApiPermission("rbac:ideas:create")]
    public async Task<ActionResult> Create([FromBody] CreateIdeaRequest request)
    {
        var id = await _ideaService.CreateAsync(request, CurrentTenantId);
        await WriteAuditAsync(_operationLogService, "IDEA", "CREATE", id, request.Title,
            afterData: new { request.Title, request.Tags, request.Status });
        return Success(new { Id = id }, "点子已创建");
    }

    /// <summary>
    /// 更新点子
    /// </summary>
    [HttpPut("{id}")]
    [ApiPermission("rbac:ideas:update")]
    public async Task<ActionResult> Update(long id, [FromBody] UpdateIdeaRequest request)
    {
        if (id != request.Id)
        {
            return Fail("ID 不匹配");
        }

        await _ideaService.UpdateAsync(request, CurrentTenantId);
        await WriteAuditAsync(_operationLogService, "IDEA", "UPDATE", id, request.Title, afterData: request);
        return Success("点子已更新");
    }

    /// <summary>
    /// 删除点子（软删除）
    /// </summary>
    [HttpDelete("{id}")]
    [ApiPermission("rbac:ideas:delete")]
    public async Task<ActionResult> Delete(long id)
    {
        await _ideaService.DeleteAsync(CurrentTenantId, id);
        await WriteAuditAsync(_operationLogService, "IDEA", "DELETE", id);
        return Success("点子已删除");
    }
}
