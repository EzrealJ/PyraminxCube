using PyraminxCube.Todos.Core.Models;

namespace PyraminxCube.Todos.Core.Services;

/// <summary>
/// 待办服务契约：个人任务的记录、流转与检索
/// </summary>
public interface ITodoService
{
    /// <summary>
    /// 创建待办
    /// </summary>
    Task<long> CreateAsync(CreateTodoRequest request, long tenantId, CancellationToken cancellationToken = default);

    /// <summary>
    /// 更新待办（含状态）
    /// </summary>
    Task UpdateAsync(UpdateTodoRequest request, long tenantId, CancellationToken cancellationToken = default);

    /// <summary>
    /// 标记完成（记录完成时间）
    /// </summary>
    Task CompleteAsync(long tenantId, long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// 重开为待办
    /// </summary>
    Task ReopenAsync(long tenantId, long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// 删除待办（软删除）
    /// </summary>
    Task DeleteAsync(long tenantId, long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询待办（状态/优先级/关键字/逾期筛选）
    /// </summary>
    Task<TodoPage> GetPagedListAsync(TodoQuery query, CancellationToken cancellationToken = default);
}
