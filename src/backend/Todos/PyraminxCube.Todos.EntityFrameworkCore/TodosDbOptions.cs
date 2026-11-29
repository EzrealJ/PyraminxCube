namespace PyraminxCube.Todos.EntityFrameworkCore;

/// <summary>
/// 待办中心支持的数据库类型
/// </summary>
public enum TodosDbType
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
/// 待办中心数据库配置选项
/// </summary>
public class TodosDbOptions
{
    /// <summary>
    /// 数据库类型
    /// </summary>
    public TodosDbType DbType { get; set; } = TodosDbType.Sqlite;

    /// <summary>
    /// 连接字符串
    /// </summary>
    public string ConnectionString { get; set; } = "Data Source=todos.db";

    /// <summary>
    /// MySQL 服务器版本（仅 MySQL 需要；不设则自动探测服务器版本）
    /// </summary>
    public string? MySqlVersion { get; set; }
}
