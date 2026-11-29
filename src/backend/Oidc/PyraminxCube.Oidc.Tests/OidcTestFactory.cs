using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Hosting;

namespace PyraminxCube.Oidc.Tests;

/// <summary>
/// OIDC 提供方流程测试宿主（复用组合示例 WebApp，Development 环境）
/// SQLite 内存库 + 常开连接（与 WebApp.Tests 工厂同模式，多库隔离）
/// </summary>
public sealed class OidcTestFactory : WebApplicationFactory<Program>
{
    private const string JwtSecret = "PyraminxCube-Integration-Test-Secret-Key-32+Chars!";

    private readonly List<SqliteConnection> _keepAlive = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        foreach (var (key, name) in new[]
                 {
                     ("ConnectionStrings:RbacDb", "rbac"),
                     ("ConnectionStrings:AuditLogDb", "auditlog"),
                     ("ConnectionStrings:IdeasDb", "ideas"),
                     ("ConnectionStrings:TodosDb", "todos"),
                     ("ConnectionStrings:OidcDb", "oidc")
                 })
        {
            var connectionString = $"DataSource=file:{name}-oidc-{Guid.NewGuid()};Mode=Memory;Cache=Shared";
            builder.UseSetting(key, connectionString);
            var connection = new SqliteConnection(connectionString);
            connection.Open();
            _keepAlive.Add(connection);
        }

        builder.UseSetting("Authentication:Jwt:Secret", JwtSecret);
        builder.UseSetting("Authentication:Jwt:Issuer", "PyraminxCube");
        builder.UseSetting("Authentication:Jwt:Audience", "PyraminxCube.WebApp");
        // OpenIddict 7 校验请求 Host 与 issuer 的一致性,工厂客户端的 Host 是 localhost(80)
        builder.UseSetting("Oidc:Issuer", "http://localhost");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var connection in _keepAlive)
            {
                connection.Dispose();
            }
        }

        base.Dispose(disposing);
    }
}
