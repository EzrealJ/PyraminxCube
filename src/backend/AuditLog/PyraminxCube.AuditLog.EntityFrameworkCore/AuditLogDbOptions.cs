namespace PyraminxCube.AuditLog.EntityFrameworkCore;

/// <summary>
/// 审计日志支持的数据库类型
/// </summary>
public enum AuditLogDbType
{
    /// <summary>
    /// SQLite（默认，适合开发和轻量部署）
    /// </summary>
    Sqlite,

    /// <summary>
    /// MySQL / MariaDB
    /// </summary>
    MySql,

    /// <summary>
    /// SQL Server
    /// </summary>
    SqlServer,

    /// <summary>
    /// PostgreSQL
    /// </summary>
    PostgreSql
}

/// <summary>
/// 审计日志数据库配置选项
/// </summary>
public class AuditLogDbOptions
{
    /// <summary>
    /// 数据库类型
    /// </summary>
    public AuditLogDbType DbType { get; set; } = AuditLogDbType.Sqlite;

    /// <summary>
    /// 连接字符串
    /// </summary>
    public string ConnectionString { get; set; } = "Data Source=auditlog.db";

    /// <summary>
    /// MySQL 服务器版本（仅 MySQL 需要；不设则自动探测服务器版本）
    /// </summary>
    public string? MySqlVersion { get; set; }
}
