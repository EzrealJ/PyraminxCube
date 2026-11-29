namespace PyraminxCube.Todos.Core.Models;

/// <summary>
/// 待办状态常量
/// </summary>
public static class TodoStatus
{
    /// <summary>待办（默认）</summary>
    public const int Pending = 0;

    /// <summary>进行中</summary>
    public const int InProgress = 1;

    /// <summary>已完成</summary>
    public const int Completed = 2;

    /// <summary>已取消</summary>
    public const int Cancelled = 3;
}

/// <summary>
/// 优先级常量
/// </summary>
public static class TodoPriority
{
    /// <summary>低</summary>
    public const int Low = 0;

    /// <summary>中</summary>
    public const int Medium = 1;

    /// <summary>高</summary>
    public const int High = 2;
}

/// <summary>
/// 创建待办请求
/// </summary>
public class CreateTodoRequest
{
    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 备注
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 优先级（默认中）
    /// </summary>
    public int Priority { get; set; } = TodoPriority.Medium;

    /// <summary>
    /// 到期时间（UTC，可空 = 无期限）
    /// </summary>
    public DateTime? DueAt { get; set; }
}

/// <summary>
/// 更新待办请求
/// </summary>
public class UpdateTodoRequest
{
    /// <summary>
    /// 待办ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 备注
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 优先级
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// 到期时间（UTC，可空）
    /// </summary>
    public DateTime? DueAt { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int Status { get; set; }
}

/// <summary>
/// 待办查询条件
/// </summary>
public class TodoQuery
{
    /// <summary>
    /// 租户ID（隔离参数，必填）
    /// </summary>
    public long TenantId { get; set; }

    /// <summary>
    /// 状态（null = 全部）
    /// </summary>
    public int? Status { get; set; }

    /// <summary>
    /// 优先级（null = 全部）
    /// </summary>
    public int? Priority { get; set; }

    /// <summary>
    /// 关键字（标题/备注包含匹配）
    /// </summary>
    public string? Keyword { get; set; }

    /// <summary>
    /// 只看逾期（未完成且到期时间已过）
    /// </summary>
    public bool OverdueOnly { get; set; }

    /// <summary>
    /// 页码（从 1 开始）
    /// </summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>
    /// 每页条数（1-100）
    /// </summary>
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// 待办列表项
/// </summary>
public class TodoListItem
{
    /// <summary>
    /// 待办ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 备注
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 优先级
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// 到期时间（UTC，可空）
    /// </summary>
    public DateTime? DueAt { get; set; }

    /// <summary>
    /// 是否逾期（未完成且到期时间已过）
    /// </summary>
    public bool IsOverdue { get; set; }

    /// <summary>
    /// 完成时间（UTC，可空）
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// 创建时间（UTC）
    /// </summary>
    public DateTime CreateTime { get; set; }
}

/// <summary>
/// 待办分页结果
/// </summary>
public class TodoPage
{
    /// <summary>
    /// 当前页数据
    /// </summary>
    public List<TodoListItem> Items { get; set; } = [];

    /// <summary>
    /// 总记录数
    /// </summary>
    public long TotalCount { get; set; }
}
