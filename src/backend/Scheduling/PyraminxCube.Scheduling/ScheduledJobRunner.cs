using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PyraminxCube.Utils.DistributedLock;

namespace PyraminxCube.Scheduling;

/// <summary>
/// 定时任务后台调度器：每个注册任务一个独立循环，任务异常不影响调度器与其他任务。
/// 注册清单延迟读取——ExecuteAsync 启动时所有 AddScheduledJob 已注册完毕。
/// </summary>
public sealed class ScheduledJobRunner(
    IServiceProvider serviceProvider,
    ScheduledJobRunnerHolder holder,
    SchedulingOptions options,
    ILogger<ScheduledJobRunner> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        if (!options.Enabled)
        {
            logger.LogInformation("定时调度已全局禁用（Scheduling:Enabled=false）");
            return;
        }

        var registrations = holder.Registrations;
        logger.LogInformation("定时调度启动，共 {Count} 个任务", registrations.Count);

        var loops = registrations.Select(r => RunLoopAsync(r, cancellationToken));
        await Task.WhenAll(loops);
    }

    private async Task RunLoopAsync(ScheduledJobRegistration registration, CancellationToken cancellationToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(registration.IntervalSeconds, 1));

        try
        {
            if (!registration.RunOnStart)
            {
                await Task.Delay(interval, cancellationToken);
            }

            while (!cancellationToken.IsCancellationRequested)
            {
                await RunOnceAsync(registration, cancellationToken);

                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                await Task.Delay(interval, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // 正常停机
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "任务 {Job} 调度循环意外终止", registration.Name);
        }
    }

    private async Task RunOnceAsync(ScheduledJobRegistration registration, CancellationToken cancellationToken)
    {
        try
        {
            var job = (IScheduledJob?)serviceProvider.GetService(registration.JobType);
            if (job == null)
            {
                logger.LogError("任务 {Job} 无法从容器解析（类型 {Type}），跳过本次执行",
                    registration.Name, registration.JobType.Name);
                return;
            }

            if (registration.UseDistributedLock)
            {
                await ExecuteWithDistributedLockAsync(registration, job, cancellationToken);
            }
            else
            {
                logger.LogDebug("执行任务 {Job}", registration.Name);
                await job.ExecuteAsync(cancellationToken);
                logger.LogDebug("任务 {Job} 执行完成", registration.Name);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // 任务自身的异常只记录，不影响下一次调度
            logger.LogError(ex, "任务 {Job} 执行抛出异常", registration.Name);
        }
    }

    private async Task ExecuteWithDistributedLockAsync(
        ScheduledJobRegistration registration,
        IScheduledJob job,
        CancellationToken cancellationToken)
    {
        var distributedLock = serviceProvider.GetService<IDistributedLock>();
        if (distributedLock == null)
        {
            throw new InvalidOperationException(
                $"任务 {registration.Name} 启用了 UseDistributedLock，但容器中未注册 IDistributedLock。" +
                "请引入 PyraminxCube.Cache.Redis 并注册 Redis 分布式锁实现（或将该任务的 UseDistributedLock 关闭）");
        }

        var lockToken = $"{options.LockKeyPrefix}:{registration.Name}";
        var expiry = TimeSpan.FromSeconds(Math.Max(registration.LockExpirySeconds, 1));

        distributedLock.TryLock(
            lockToken,
            expiry,
            action: () =>
            {
                logger.LogDebug("任务 {Job} 获得锁 {LockToken}，开始执行", registration.Name, lockToken);
                job.ExecuteAsync(cancellationToken).GetAwaiter().GetResult();
                logger.LogDebug("任务 {Job} 执行完成", registration.Name);
            },
            actionOnFailed: () =>
                logger.LogInformation("任务 {Job} 未获得锁 {LockToken}（其他实例执行中），跳过本次",
                    registration.Name, lockToken));

        await Task.CompletedTask;
    }
}
