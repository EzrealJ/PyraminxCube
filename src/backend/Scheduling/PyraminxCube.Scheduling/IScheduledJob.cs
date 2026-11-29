namespace PyraminxCube.Scheduling;

/// <summary>
/// 定时任务契约：实现本接口并经 <c>AddScheduledJob&lt;TJob&gt;()</c> 注册即可被调度
/// </summary>
public interface IScheduledJob
{
    /// <summary>
    /// 任务名（日志标识与分布式锁键的一部分，需唯一）
    /// </summary>
    string Name { get; }

    /// <summary>
    /// 执行一次任务；实现方应自行保证幂等（多实例 + 锁过期续期场景下可能偶发重入）
    /// </summary>
    /// <param name="cancellationToken">宿主停机令牌</param>
    Task ExecuteAsync(CancellationToken cancellationToken);
}
