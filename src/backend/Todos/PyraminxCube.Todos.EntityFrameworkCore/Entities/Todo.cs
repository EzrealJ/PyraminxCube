namespace PyraminxCube.Todos.EntityFrameworkCore.Entities;

/// <summary>
/// 待办任务（软删除，按租户隔离）
/// </summary>
public class Todo
{
    /// <summary>
    /// 待办ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 租户ID
    /// </summary>
    public long TenantId { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 备注
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 状态：0-待办 1-进行中 2-已完成 3-已取消
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 优先级：0-低 1-中 2-高
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// 到期时间（UTC，可空 = 无期限）
    /// </summary>
    public DateTime? DueAt { get; set; }

    /// <summary>
    /// 完成时间（UTC，可空）
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// 是否删除（软删除）
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// 创建时间（UTC）
    /// </summary>
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 修改时间（UTC）
    /// </summary>
    public DateTime ModifyTime { get; set; }
}
