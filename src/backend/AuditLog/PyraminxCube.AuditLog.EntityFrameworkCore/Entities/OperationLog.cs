namespace PyraminxCube.AuditLog.EntityFrameworkCore.Entities;

/// <summary>
/// 操作日志（追加写入，不修改不物理删除，按租户隔离）
/// </summary>
public class OperationLog
{
    /// <summary>
    /// 日志ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 租户ID
    /// </summary>
    public long TenantId { get; set; }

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
    /// 操作前数据（JSON）
    /// </summary>
    public string? BeforeData { get; set; }

    /// <summary>
    /// 操作后数据（JSON）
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

    /// <summary>
    /// 操作时间（UTC）
    /// </summary>
    public DateTime CreateTime { get; set; }
}
