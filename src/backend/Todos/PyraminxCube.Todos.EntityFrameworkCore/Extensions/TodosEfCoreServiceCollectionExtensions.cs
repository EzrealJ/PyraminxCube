using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PyraminxCube.Todos.Core.Services;
using PyraminxCube.Todos.EntityFrameworkCore.Services;

namespace PyraminxCube.Todos.EntityFrameworkCore.Extensions;

/// <summary>
/// 待办中心 EF Core 服务注册扩展
/// </summary>
public static class TodosEfCoreServiceCollectionExtensions
{
    /// <summary>
    /// 注册待办中心积木：DbContext（按数据库类型选择 provider）与待办服务。
    /// 建表由宿主启动时调用 <c>todosContext.Database.EnsureCreatedAsync()</c> 完成。
    /// </summary>
    public static IServiceCollection AddTodosEntityFrameworkCore(
        this IServiceCollection services,
        Action<TodosDbOptions> configure)
    {
        var options = new TodosDbOptions();
        configure(options);

        services.AddDbContext<TodosDbContext>(dbBuilder => ConfigureDbContext(dbBuilder, options));
        services.AddScoped<ITodoService, TodoService>();

        return services;
    }

    private static void ConfigureDbContext(DbContextOptionsBuilder builder, TodosDbOptions options)
    {
        switch (options.DbType)
        {
            case TodosDbType.Sqlite:
                builder.UseSqlite(options.ConnectionString);
                break;

            case TodosDbType.MySql:
                var serverVersion = options.MySqlVersion != null
                    ? ServerVersion.Parse(options.MySqlVersion)
                    : ServerVersion.AutoDetect(options.ConnectionString);
                builder.UseMySql(options.ConnectionString, serverVersion);
                break;

            case TodosDbType.SqlServer:
                builder.UseSqlServer(options.ConnectionString);
                break;

            case TodosDbType.PostgreSql:
                builder.UseNpgsql(options.ConnectionString);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(options.DbType), options.DbType, "不支持的数据库类型");
        }
    }
}
