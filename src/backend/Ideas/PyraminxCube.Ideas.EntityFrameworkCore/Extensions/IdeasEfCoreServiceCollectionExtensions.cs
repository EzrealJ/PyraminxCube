using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PyraminxCube.Ideas.Core.Services;
using PyraminxCube.Ideas.EntityFrameworkCore.Services;

namespace PyraminxCube.Ideas.EntityFrameworkCore.Extensions;

/// <summary>
/// 点子库 EF Core 服务注册扩展
/// </summary>
public static class IdeasEfCoreServiceCollectionExtensions
{
    /// <summary>
    /// 注册点子库积木：DbContext（按数据库类型选择 provider）与点子服务。
    /// 建表由宿主启动时调用 <c>ideasContext.Database.EnsureCreatedAsync()</c> 完成。
    /// </summary>
    /// <param name="services">服务集合</param>
    /// <param name="configure">配置委托（数据库类型与连接字符串）</param>
    /// <returns>服务集合</returns>
    public static IServiceCollection AddIdeasEntityFrameworkCore(
        this IServiceCollection services,
        Action<IdeasDbOptions> configure)
    {
        var options = new IdeasDbOptions();
        configure(options);

        services.AddDbContext<IdeasDbContext>(dbBuilder => ConfigureDbContext(dbBuilder, options));
        services.AddScoped<IIdeaService, IdeaService>();

        return services;
    }

    /// <summary>
    /// 按数据库类型配置 provider
    /// </summary>
    private static void ConfigureDbContext(DbContextOptionsBuilder builder, IdeasDbOptions options)
    {
        switch (options.DbType)
        {
            case IdeasDbType.Sqlite:
                builder.UseSqlite(options.ConnectionString);
                break;

            case IdeasDbType.MySql:
                var serverVersion = options.MySqlVersion != null
                    ? ServerVersion.Parse(options.MySqlVersion)
                    : ServerVersion.AutoDetect(options.ConnectionString);
                builder.UseMySql(options.ConnectionString, serverVersion);
                break;

            case IdeasDbType.SqlServer:
                builder.UseSqlServer(options.ConnectionString);
                break;

            case IdeasDbType.PostgreSql:
                builder.UseNpgsql(options.ConnectionString);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(options.DbType), options.DbType, "不支持的数据库类型");
        }
    }
}
