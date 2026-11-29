# changes 台账 · 定时任务积木

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 依赖 | 新增 | 新增积木块 `PyraminxCube.Scheduling`（单包：契约 + 宿主后台调度实现）及测试项目，登记 `PyraminxCube.sln` | Scheduling |
| 接口(API) | 新增 | `IScheduledJob` 契约（Name + ExecuteAsync）；`AddScheduledJobs()` / `AddScheduledJob<T>()` 注册扩展（间隔 / 启用 / RunOnStart / 分布式锁开关与过期时间） | Scheduling |
| 行为(逻辑) | 新增 | `ScheduledJobRunner`（BackgroundService）：每任务独立循环；异常捕获不影响调度器；`UseDistributedLock` 时经 `IDistributedLock.TryLock` 防多实例重复执行（复用 Cache 积木抽象，未注册锁实现时显式报错） | Scheduling |
| 依赖 | 修改 | Scheduling 引用 `PyraminxCube.Utils`（IDistributedLock 抽象，块间仅依赖抽象） | Scheduling |
