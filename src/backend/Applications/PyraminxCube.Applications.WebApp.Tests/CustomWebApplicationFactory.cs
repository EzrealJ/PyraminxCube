using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace PyraminxCube.Applications.WebApp.Tests;

/// <summary>
/// 集成测试专用 WebApplicationFactory。
/// <para>Development 环境下 WebApp 启动流程会执行 SQLite EnsureCreated 与 RbacDataSeeder 种子注入，
/// 因此这里为每个工厂实例分配一个独立的 SQLite 共享内存库（库名含 Guid），测试类之间互不干扰。</para>
/// <para>共享内存库的生存期依赖"至少一条打开的连接"，故持有一条常开连接直到工厂释放。</para>
/// </summary>
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// 测试用 JWT 签名密钥（满足至少 32 字符的校验要求）
    /// </summary>
    private const string JwtSecret = "PyraminxCube-Integration-Test-Secret-Key-32+Chars!";

    /// <summary>
    /// 独立的 SQLite 共享内存库连接串
    /// </summary>
    private readonly string _connectionString =
        "DataSource=file:rbac-test-" + Guid.NewGuid() + ";Mode=Memory;Cache=Shared";

    /// <summary>
    /// 审计日志内存库连接串（与 RBAC 库同理，独立隔离）
    /// </summary>
    private readonly string _auditConnectionString =
        "DataSource=file:auditlog-test-" + Guid.NewGuid() + ";Mode=Memory;Cache=Shared";

    /// <summary>
    /// 点子库内存库连接串（与 RBAC 库同理，独立隔离）
    /// </summary>
    private readonly string _ideasConnectionString =
        "DataSource=file:ideas-test-" + Guid.NewGuid() + ";Mode=Memory;Cache=Shared";

    /// <summary>
    /// 维持共享内存库生存期的常开连接
    /// </summary>
    private SqliteConnection? _keepAliveConnection;

    /// <summary>
    /// 维持审计日志内存库生存期的常开连接
    /// </summary>
    private SqliteConnection? _auditKeepAliveConnection;

    /// <summary>
    /// 维持点子库内存库生存期的常开连接
    /// </summary>
    private SqliteConnection? _ideasKeepAliveConnection;

    /// <summary>
    /// 配置测试宿主：Development 环境 + 清空并重设内存配置（数据库连接串与 JWT 参数均为确定值）
    /// </summary>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // minimal hosting（WebApplication.CreateBuilder）下 Program.cs 在 builder.Build() 之前就会
        // 消费 ConnectionStrings:RbacDb 与 Authentication:Jwt（EF 连接、JwtBearer 验证参数），
        // IApplicationBuilder 级别的 ConfigureAppConfiguration 覆盖来不及时序；
        // UseSetting 走宿主级配置，在 CreateBuilder 内部即合入最终配置树，可保证覆盖生效。
        builder.UseSetting("ConnectionStrings:RbacDb", _connectionString);
        builder.UseSetting("ConnectionStrings:AuditLogDb", _auditConnectionString);
        builder.UseSetting("ConnectionStrings:IdeasDb", _ideasConnectionString);
        builder.UseSetting("Authentication:Jwt:Secret", JwtSecret);
        builder.UseSetting("Authentication:Jwt:Issuer", "PyraminxCube");
        builder.UseSetting("Authentication:Jwt:Audience", "PyraminxCube.WebApp");
        builder.UseSetting("Authentication:Jwt:AccessTokenExpiresMinutes", "120");
        builder.UseSetting("Authentication:Jwt:RefreshTokenExpiresDays", "7");

        // 共享内存库必须始终保持至少一条打开的连接，否则最后一条连接断开时库会被销毁
        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
        _auditKeepAliveConnection = new SqliteConnection(_auditConnectionString);
        _auditKeepAliveConnection.Open();
        _ideasKeepAliveConnection = new SqliteConnection(_ideasConnectionString);
        _ideasKeepAliveConnection.Open();
    }

    /// <summary>
    /// 释放工厂时关闭常开连接，让对应的内存库随之销毁
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _keepAliveConnection?.Dispose();
            _keepAliveConnection = null;
            _auditKeepAliveConnection?.Dispose();
            _auditKeepAliveConnection = null;
            _ideasKeepAliveConnection?.Dispose();
            _ideasKeepAliveConnection = null;
        }

        base.Dispose(disposing);
    }
}
