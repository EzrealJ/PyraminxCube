using Microsoft.Extensions.DependencyInjection;

namespace PyraminxCube.Scheduling;

/// <summary>
/// 定时任务注册扩展
/// </summary>
public static class SchedulingServiceCollectionExtensions
{
    /// <summary>
    /// 注册定时调度基础设施（全局开关与锁键前缀）。必须在 AddScheduledJob 之前调用。
    /// </summary>
    /// <param name="services">服务集合</param>
    /// <param name="configure">全局选项</param>
    /// <returns>服务集合</returns>
    public static IServiceCollection AddScheduledJobs(
        this IServiceCollection services,
        Action<SchedulingOptions>? configure = null)
    {
        var options = new SchedulingOptions();
        configure?.Invoke(options);

        var holder = new ScheduledJobRunnerHolder { Options = options };
        services.AddSingleton(options);
        services.AddSingleton(holder);
        services.AddSingleton<ScheduledJobRunner>();
        services.AddHostedService(sp => sp.GetRequiredService<ScheduledJobRunner>());

        return services;
    }

    /// <summary>
    /// 注册一个定时任务及其调度参数
    /// </summary>
    /// <typeparam name="TJob">任务实现类型（同时注册为自身服务）</typeparam>
    /// <param name="services">服务集合</param>
    /// <param name="configure">任务调度参数（间隔 / 启用 / 启动即跑 / 分布式锁）</param>
    /// <returns>服务集合</returns>
    public static IServiceCollection AddScheduledJob<TJob>(
        this IServiceCollection services,
        Action<ScheduledJobRegistration>? configure = null)
        where TJob : class, IScheduledJob
    {
        var registration = new ScheduledJobRegistration { JobType = typeof(TJob), Name = typeof(TJob).Name };
        configure?.Invoke(registration);
        if (string.IsNullOrWhiteSpace(registration.Name))
        {
            registration.Name = typeof(TJob).Name;
        }

        services.AddScoped<TJob>();
        services.GetScheduledJobRunnerHolder().Registrations.Add(registration);

        return services;
    }

    private static ScheduledJobRunnerHolder GetScheduledJobRunnerHolder(this IServiceCollection services)
    {
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(ScheduledJobRunnerHolder));
        if (descriptor?.ImplementationInstance is ScheduledJobRunnerHolder holder)
        {
            return holder;
        }

        throw new InvalidOperationException(
            "请先调用 AddScheduledJobs() 再注册具体任务");
    }
}

/// <summary>
/// 注册收集器：AddScheduledJobs 创建，AddScheduledJob 追加；Runner 启动时读取
/// </summary>
public sealed class ScheduledJobRunnerHolder
{
    /// <summary>
    /// 全局选项
    /// </summary>
    public SchedulingOptions Options { get; init; } = new();

    /// <summary>
    /// 已注册的任务清单
    /// </summary>
    public List<ScheduledJobRegistration> Registrations { get; } = [];
}
