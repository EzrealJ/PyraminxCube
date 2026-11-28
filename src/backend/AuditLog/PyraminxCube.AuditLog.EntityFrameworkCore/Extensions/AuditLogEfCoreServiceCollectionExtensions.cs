using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PyraminxCube.AuditLog.Core.Services;
using PyraminxCube.AuditLog.EntityFrameworkCore.Services;

namespace PyraminxCube.AuditLog.EntityFrameworkCore.Extensions;

/// <summary>
/// 审计日志 EF Core 服务注册扩展
/// </summary>
public static class AuditLogEfCoreServiceCollectionExtensions
{
    /// <summary>
    /// 注册审计日志积木：DbContext（按数据库类型选择 provider）与操作日志服务。
    /// 建表由宿主启动时调用 <c>auditLogContext.Database.EnsureCreatedAsync()</c> 完成。
    /// </summary>
    /// <param name="services">服务集合</param>
    /// <param name="configure">配置委托（数据库类型与连接字符串）</param>
    /// <returns>服务集合</returns>
    public static IServiceCollection AddAuditLogEntityFrameworkCore(
        this IServiceCollection services,
        Action<AuditLogDbOptions> configure)
    {
        var options = new AuditLogDbOptions();
        configure(options);

        services.AddDbContext<AuditLogDbContext>(dbBuilder => ConfigureDbContext(dbBuilder, options));
        services.AddScoped<IOperationLogService, OperationLogService>();

        return services;
    }

    /// <summary>
    /// 按数据库类型配置 provider
    /// </summary>
    private static void ConfigureDbContext(DbContextOptionsBuilder builder, AuditLogDbOptions options)
    {
        switch (options.DbType)
        {
            case AuditLogDbType.Sqlite:
                builder.UseSqlite(options.ConnectionString);
                break;

            case AuditLogDbType.MySql:
                var serverVersion = options.MySqlVersion != null
                    ? ServerVersion.Parse(options.MySqlVersion)
                    : ServerVersion.AutoDetect(options.ConnectionString);
                builder.UseMySql(options.ConnectionString, serverVersion);
                break;

            case AuditLogDbType.SqlServer:
                builder.UseSqlServer(options.ConnectionString);
                break;

            case AuditLogDbType.PostgreSql:
                builder.UseNpgsql(options.ConnectionString);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(options.DbType), options.DbType, "不支持的数据库类型");
        }
    }
}
