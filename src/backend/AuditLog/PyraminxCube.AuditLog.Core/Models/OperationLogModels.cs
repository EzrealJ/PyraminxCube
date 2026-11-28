namespace PyraminxCube.AuditLog.Core.Models;

/// <summary>
/// 操作日志写入条目
/// </summary>
public class OperationLogEntry
{
    /// <summary>
    /// 操作用户ID
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 操作用户名（冗余存储，防止用户删除后日志失去归属）
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// 操作模块（如 USER / ROLE / PERMISSION）
    /// </summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>
    /// 操作类型（如 CREATE / UPDATE / DELETE / RESET_PASSWORD）
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// 目标类型（如 USER / ROLE）
    /// </summary>
    public string TargetType { get; set; } = string.Empty;

    /// <summary>
    /// 目标ID
    /// </summary>
    public long TargetId { get; set; }

    /// <summary>
    /// 目标名称
    /// </summary>
    public string? TargetName { get; set; }

    /// <summary>
    /// 操作前数据（JSON，可为空）
    /// </summary>
    public string? BeforeData { get; set; }

    /// <summary>
    /// 操作后数据（JSON，可为空）
    /// </summary>
    public string? AfterData { get; set; }

    /// <summary>
    /// 操作者 IP 地址
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// 操作者 User-Agent
    /// </summary>
    public string? UserAgent { get; set; }
}

/// <summary>
/// 操作日志查询条件
/// </summary>
public class OperationLogQuery
{
    /// <summary>
    /// 租户ID（隔离参数，必填）
    /// </summary>
    public long TenantId { get; set; }

    /// <summary>
    /// 模块精确匹配
    /// </summary>
    public string? Module { get; set; }

    /// <summary>
    /// 操作类型精确匹配
    /// </summary>
    public string? Action { get; set; }

    /// <summary>
    /// 操作用户名（包含匹配）
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// 起始时间（含）
    /// </summary>
    public DateTime? StartTime { get; set; }

    /// <summary>
    /// 结束时间（含）
    /// </summary>
    public DateTime? EndTime { get; set; }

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
/// 操作日志列表项
/// </summary>
public class OperationLogListItem
{
    /// <summary>
    /// 日志ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 操作用户ID
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 操作用户名
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// 操作模块
    /// </summary>
    public string Module { get; set; } = string.Empty;

    /// <summary>
    /// 操作类型
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// 目标类型
    /// </summary>
    public string TargetType { get; set; } = string.Empty;

    /// <summary>
    /// 目标ID
    /// </summary>
    public long TargetId { get; set; }

    /// <summary>
    /// 目标名称
    /// </summary>
    public string? TargetName { get; set; }

    /// <summary>
    /// 操作者 IP 地址
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// 操作时间
    /// </summary>
    public DateTime CreateTime { get; set; }
}

/// <summary>
/// 操作日志详情（列表项 + 前后数据与 UA）
/// </summary>
public class OperationLogDetail : OperationLogListItem
{
    /// <summary>
    /// 操作前数据（JSON）
    /// </summary>
    public string? BeforeData { get; set; }

    /// <summary>
    /// 操作后数据（JSON）
    /// </summary>
    public string? AfterData { get; set; }

    /// <summary>
    /// 操作者 User-Agent
    /// </summary>
    public string? UserAgent { get; set; }
}

/// <summary>
/// 操作日志分页结果
/// </summary>
public class OperationLogPage
{
    /// <summary>
    /// 当前页数据
    /// </summary>
    public List<OperationLogListItem> Items { get; set; } = [];

    /// <summary>
    /// 总记录数
    /// </summary>
    public long TotalCount { get; set; }
}
