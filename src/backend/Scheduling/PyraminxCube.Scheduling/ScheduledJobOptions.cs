namespace PyraminxCube.Scheduling;

/// <summary>
/// 单个定时任务的注册项
/// </summary>
public sealed class ScheduledJobRegistration
{
    /// <summary>
    /// 任务实现类型
    /// </summary>
    public required Type JobType { get; init; }

    /// <summary>
    /// 任务名（默认取类型名）
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 执行间隔（秒）
    /// </summary>
    public int IntervalSeconds { get; set; } = 60;

    /// <summary>
    /// 是否启用
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 宿主启动后是否立即执行一次（默认先等一个间隔）
    /// </summary>
    public bool RunOnStart { get; set; }

    /// <summary>
    /// 是否使用分布式锁防多实例重复执行（需要容器中注册 IDistributedLock，如 Redis 实现）
    /// </summary>
    public bool UseDistributedLock { get; set; }

    /// <summary>
    /// 分布式锁过期时间（秒）；应大于任务最长执行时长，避免执行中被其他实例抢锁
    /// </summary>
    public int LockExpirySeconds { get; set; } = 300;
}

/// <summary>
/// 调度全局选项
/// </summary>
public sealed class SchedulingOptions
{
    /// <summary>
    /// 调度总开关（false 时所有任务不执行）
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 分布式锁键前缀
    /// </summary>
    public string LockKeyPrefix { get; set; } = "pyraminx:scheduling";
}
