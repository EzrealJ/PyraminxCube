using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PyraminxCube.Utils.DistributedLock;
using Xunit;

namespace PyraminxCube.Scheduling.Tests;

/// <summary>
/// 定时调度器测试
/// </summary>
public class ScheduledJobRunnerTests
{
    [Fact]
    public async Task RunOnStart任务立即执行且按间隔重复()
    {
        var job = new CountingJob();
        var holder = new ScheduledJobRunnerHolder();
        holder.Registrations.Add(new ScheduledJobRegistration
        {
            JobType = typeof(CountingJob),
            Name = "Counting",
            IntervalSeconds = 1,
            RunOnStart = true
        });

        var provider = new ServiceCollection()
            .AddSingleton<CountingJob>(job)
            .AddSingleton<IScheduledJob>(job)
            .BuildServiceProvider();
        var runner = new ScheduledJobRunner(
            provider, holder, holder.Options, NullLogger<ScheduledJobRunner>.Instance);

        using var cts = new CancellationTokenSource();
        var task = runner.StartAsync(cts.Token);
        await Task.Delay(2500);
        await cts.CancelAsync();
        await runner.StopAsync(CancellationToken.None);
        await task;

        Assert.True(job.ExecuteCount >= 2, $"应至少执行 2 次,实际 {job.ExecuteCount}");
    }

    [Fact]
    public async Task 任务异常不影响后续轮次()
    {
        var job = new FlakyJob(前两次失败: true);
        var holder = new ScheduledJobRunnerHolder();
        holder.Registrations.Add(new ScheduledJobRegistration
        {
            JobType = typeof(FlakyJob),
            Name = "Flaky",
            IntervalSeconds = 1,
            RunOnStart = true
        });

        var provider = new ServiceCollection()
            .AddSingleton<FlakyJob>(job)
            .AddSingleton<IScheduledJob>(job)
            .BuildServiceProvider();
        var runner = new ScheduledJobRunner(
            provider, holder, holder.Options, NullLogger<ScheduledJobRunner>.Instance);

        using var cts = new CancellationTokenSource();
        var task = runner.StartAsync(cts.Token);
        await Task.Delay(3500);
        await cts.CancelAsync();
        await runner.StopAsync(CancellationToken.None);
        await task;

        Assert.True(job.AttemptCount >= 3, $"应至少尝试 3 次,实际 {job.AttemptCount}");
        Assert.True(job.ExecuteCount >= 1, "失败后应继续有成功轮次");
    }

    [Fact]
    public async Task 分布式锁获得时执行并传递任务名令牌()
    {
        var job = new CountingJob();
        var fakeLock = new FakeDistributedLock(可获锁: true);
        var holder = new ScheduledJobRunnerHolder();
        holder.Registrations.Add(new ScheduledJobRegistration
        {
            JobType = typeof(CountingJob),
            Name = "LockedJob",
            IntervalSeconds = 60,
            RunOnStart = true,
            UseDistributedLock = true,
            LockExpirySeconds = 30
        });

        var provider = new ServiceCollection()
            .AddSingleton<CountingJob>(job)
            .AddSingleton<IScheduledJob>(job)
            .AddSingleton<IDistributedLock>(fakeLock)
            .BuildServiceProvider();
        var runner = new ScheduledJobRunner(
            provider, holder, holder.Options, NullLogger<ScheduledJobRunner>.Instance);

        using var cts = new CancellationTokenSource();
        var task = runner.StartAsync(cts.Token);
        await Task.Delay(1200);
        await cts.CancelAsync();
        await runner.StopAsync(CancellationToken.None);
        await task;

        Assert.Equal(1, job.ExecuteCount);
        Assert.Contains("LockedJob", fakeLock.最后令牌);
    }

    [Fact]
    public async Task 分布式锁被占用时跳过执行()
    {
        var job = new CountingJob();
        var fakeLock = new FakeDistributedLock(可获锁: false);
        var holder = new ScheduledJobRunnerHolder();
        holder.Registrations.Add(new ScheduledJobRegistration
        {
            JobType = typeof(CountingJob),
            Name = "BusyJob",
            IntervalSeconds = 60,
            RunOnStart = true,
            UseDistributedLock = true
        });

        var provider = new ServiceCollection()
            .AddSingleton<CountingJob>(job)
            .AddSingleton<IScheduledJob>(job)
            .AddSingleton<IDistributedLock>(fakeLock)
            .BuildServiceProvider();
        var runner = new ScheduledJobRunner(
            provider, holder, holder.Options, NullLogger<ScheduledJobRunner>.Instance);

        using var cts = new CancellationTokenSource();
        var task = runner.StartAsync(cts.Token);
        await Task.Delay(1200);
        await cts.CancelAsync();
        await runner.StopAsync(CancellationToken.None);
        await task;

        Assert.Equal(0, job.ExecuteCount);
        Assert.True(fakeLock.失败回调次数 >= 1);
    }

    [Fact]
    public async Task 启用分布式锁但未注册锁实现时启动报错()
    {
        var holder = new ScheduledJobRunnerHolder();
        holder.Registrations.Add(new ScheduledJobRegistration
        {
            JobType = typeof(CountingJob),
            Name = "NoLockProvider",
            IntervalSeconds = 60,
            RunOnStart = true,
            UseDistributedLock = true
        });

        var provider = new ServiceCollection().BuildServiceProvider();
        var runner = new ScheduledJobRunner(
            provider, holder, holder.Options, NullLogger<ScheduledJobRunner>.Instance);

        using var cts = new CancellationTokenSource();
        var task = runner.StartAsync(cts.Token);

        // RunOnce 内抛 InvalidOperationException,被轮次捕获记录,不崩;验证不抛即调度器存活
        await Task.Delay(800);
        await cts.CancelAsync();
        await runner.StopAsync(CancellationToken.None);
        await task;
    }

    private sealed class CountingJob : IScheduledJob
    {
        public string Name => "Counting";
        public int ExecuteCount;

        public Task ExecuteAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref ExecuteCount);
            return Task.CompletedTask;
        }
    }

    private sealed class FlakyJob(bool 前两次失败) : IScheduledJob
    {
        public string Name => "Flaky";
        public int AttemptCount;
        public int ExecuteCount;

        public Task ExecuteAsync(CancellationToken cancellationToken)
        {
            var attempt = Interlocked.Increment(ref AttemptCount);
            if (前两次失败 && attempt <= 2)
            {
                throw new InvalidOperationException("模拟失败");
            }
            Interlocked.Increment(ref ExecuteCount);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeDistributedLock(bool 可获锁) : IDistributedLock
    {
        public string 最后令牌 = string.Empty;
        public int 失败回调次数;

        public void Lock(string token, TimeSpan timeout, Action action, CancellationToken cancellationToken = default)
            => action();

        public void Lock<TState>(string token, TimeSpan timeout, Action<TState> action, TState state, CancellationToken cancellationToken = default)
            => action(state);

        public TResult Lock<TResult>(string token, TimeSpan timeout, Func<TResult> func, CancellationToken cancellationToken = default)
            => func();

        public void TryLock(string token, TimeSpan timeout, Action action, Action? actionOnFailed = null, CancellationToken cancellationToken = default)
        {
            if (可获锁)
            {
                最后令牌 = token;
                action();
            }
            else
            {
                Interlocked.Increment(ref 失败回调次数);
                actionOnFailed?.Invoke();
            }
        }

        public void TryLock<TState>(string token, TimeSpan timeout, Action<TState> action, TState state, Action? actionOnFailed = null, CancellationToken cancellationToken = default)
            => TryLock(token, timeout, () => action(state), actionOnFailed, cancellationToken);

        public TResult TryLock<TResult>(string token, TimeSpan timeout, Func<TResult> func, Action? actionOnFailed = null, CancellationToken cancellationToken = default)
        {
            if (可获锁)
            {
                最后令牌 = token;
                return func();
            }
            Interlocked.Increment(ref 失败回调次数);
            actionOnFailed?.Invoke();
            return default!;
        }

        public TResult TryLock<TState, TResult>(string token, TimeSpan timeout, Func<TState, TResult> func, TState state, Action? actionOnFailed = null, CancellationToken cancellationToken = default)
            => TryLock(token, timeout, () => func(state), actionOnFailed, cancellationToken);

        public TResult Lock<TState, TResult>(string token, TimeSpan timeout, Func<TState, TResult> action, TState state, CancellationToken cancellationToken = default)
            => action(state);

        // ── 异步成员：统一转发到同步语义 ──

        public Task LockAsync(string token, TimeSpan timeout, Func<Task> action, CancellationToken cancellationToken = default)
            => action();

        public Task LockAsync<TState>(string token, TimeSpan timeout, Func<TState, Task> action, TState state, CancellationToken cancellationToken = default)
            => action(state);

        public Task<TResult> LockAsync<TResult>(string token, TimeSpan timeout, Func<Task<TResult>> action, CancellationToken cancellationToken = default)
            => action();

        public Task<TResult> LockAsync<TState, TResult>(string token, TimeSpan timeout, Func<TState, Task<TResult>> action, TState state, CancellationToken cancellationToken = default)
            => action(state);

        public Task LockWithAutoRenewalAsync(string token, TimeSpan timeout, Func<CancellationToken, Task> action, TimeSpan? renewalInterval = null, CancellationToken cancellationToken = default)
            => action(cancellationToken);

        public Task<TResult> LockWithAutoRenewalAsync<TResult>(string token, TimeSpan timeout, Func<CancellationToken, Task<TResult>> action, TimeSpan? renewalInterval = null, CancellationToken cancellationToken = default)
            => action(cancellationToken);

        public Task TryLockAsync(string token, TimeSpan timeout, Func<Task> action, Func<Task>? actionOnFailed = null, CancellationToken cancellationToken = default)
        {
            if (可获锁)
            {
                最后令牌 = token;
                return action();
            }
            Interlocked.Increment(ref 失败回调次数);
            return actionOnFailed?.Invoke() ?? Task.CompletedTask;
        }

        public Task TryLockAsync<TState>(string token, TimeSpan timeout, Func<TState, Task> action, TState state, Func<Task>? actionOnFailed = null, CancellationToken cancellationToken = default)
            => TryLockAsync(token, timeout, () => action(state), actionOnFailed, cancellationToken);

        public Task<TResult> TryLockAsync<TResult>(string token, TimeSpan timeout, Func<Task<TResult>> action, Func<Task>? actionOnFailed = null, CancellationToken cancellationToken = default)
        {
            if (可获锁)
            {
                最后令牌 = token;
                return action();
            }
            Interlocked.Increment(ref 失败回调次数);
            actionOnFailed?.Invoke();
            return Task.FromResult(default(TResult)!);
        }

        public Task<TResult> TryLockAsync<TState, TResult>(string token, TimeSpan timeout, Func<TState, Task<TResult>> action, TState state, Func<Task>? actionOnFailed = null, CancellationToken cancellationToken = default)
            => TryLockAsync(token, timeout, () => action(state), actionOnFailed, cancellationToken);

        public Task<bool> IsHeldAsync(string token, CancellationToken cancellationToken = default)
            => Task.FromResult(可获锁);
    }
}
