using Microsoft.AspNetCore.Mvc;
using PyraminxCube.AuditLog.Core.Services;
using PyraminxCube.Rbac.AspNetCore.Authorization;
using PyraminxCube.Todos.Core.Models;
using PyraminxCube.Todos.Core.Services;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// 待办中心控制器
/// </summary>
public class TodosController : BaseController
{
    private readonly ITodoService _todoService;
    private readonly IOperationLogService _operationLogService;

    public TodosController(ITodoService todoService, IOperationLogService operationLogService)
    {
        _todoService = todoService;
        _operationLogService = operationLogService;
    }

    /// <summary>
    /// 分页查询待办
    /// </summary>
    [HttpGet]
    [ApiPermission("rbac:todos:list")]
    public async Task<ActionResult> GetList(
        [FromQuery] int? status,
        [FromQuery] int? priority,
        [FromQuery] string? keyword,
        [FromQuery] bool overdueOnly = false,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 20)
    {
        var page = await _todoService.GetPagedListAsync(new TodoQuery
        {
            TenantId = CurrentTenantId,
            Status = status,
            Priority = priority,
            Keyword = keyword,
            OverdueOnly = overdueOnly,
            PageIndex = pageIndex,
            PageSize = pageSize
        });

        return Success(page);
    }

    /// <summary>
    /// 创建待办
    /// </summary>
    [HttpPost]
    [ApiPermission("rbac:todos:create")]
    public async Task<ActionResult> Create([FromBody] CreateTodoRequest request)
    {
        var id = await _todoService.CreateAsync(request, CurrentTenantId);
        await WriteAuditAsync(_operationLogService, "TODO", "CREATE", id, request.Title,
            afterData: new { request.Title, request.Priority, request.DueAt });
        return Success(new { Id = id }, "待办已创建");
    }

    /// <summary>
    /// 更新待办
    /// </summary>
    [HttpPut("{id}")]
    [ApiPermission("rbac:todos:update")]
    public async Task<ActionResult> Update(long id, [FromBody] UpdateTodoRequest request)
    {
        if (id != request.Id)
        {
            return Fail("ID 不匹配");
        }

        await _todoService.UpdateAsync(request, CurrentTenantId);
        await WriteAuditAsync(_operationLogService, "TODO", "UPDATE", id, request.Title, afterData: request);
        return Success("待办已更新");
    }

    /// <summary>
    /// 标记完成
    /// </summary>
    [HttpPost("{id}/complete")]
    [ApiPermission("rbac:todos:complete")]
    public async Task<ActionResult> Complete(long id)
    {
        await _todoService.CompleteAsync(CurrentTenantId, id);
        await WriteAuditAsync(_operationLogService, "TODO", "COMPLETE", id);
        return Success("待办已完成");
    }

    /// <summary>
    /// 重开待办
    /// </summary>
    [HttpPost("{id}/reopen")]
    [ApiPermission("rbac:todos:reopen")]
    public async Task<ActionResult> Reopen(long id)
    {
        await _todoService.ReopenAsync(CurrentTenantId, id);
        await WriteAuditAsync(_operationLogService, "TODO", "REOPEN", id);
        return Success("待办已重开");
    }

    /// <summary>
    /// 删除待办（软删除）
    /// </summary>
    [HttpDelete("{id}")]
    [ApiPermission("rbac:todos:delete")]
    public async Task<ActionResult> Delete(long id)
    {
        await _todoService.DeleteAsync(CurrentTenantId, id);
        await WriteAuditAsync(_operationLogService, "TODO", "DELETE", id);
        return Success("待办已删除");
    }
}
