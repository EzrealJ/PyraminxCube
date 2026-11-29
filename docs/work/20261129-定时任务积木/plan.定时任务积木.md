# plan · 定时任务积木

> 目标：轻量定时任务基础设施（TECH_STACK 规划项），为待办中心的到期扫描提供调度底座。
> 定位：Interval 驱动的简单调度，不引 Quartz；多实例安全复用现有 IDistributedLock 抽象。

## T1 积木实现（涉及积木块：Scheduling）

- `IScheduledJob`：Name + ExecuteAsync
- `ScheduledJobOptions` / 注册项（IntervalSeconds、Enabled、RunOnStart、UseDistributedLock、LockExpiry）
- `ScheduledJobRunner`（BackgroundService）
- `AddScheduledJobs()` / `AddScheduledJob<TJob>()`

验证：`dotnet build`。

## T2 测试（涉及积木块：Scheduling）

- RunOnStart + 短间隔：任务被执行多次
- 异常任务不拖垮调度器（后续轮次继续）
- 分布式锁：拿到锁执行、拿不到跳过；锁 token 含任务名
- 未注册 IDistributedLock 且开锁开关 → 启动抛明确异常

## T3 验证与登记（涉及积木块：全部）

`dotnet test` 全绿；AGENTS.md / docs/README.md 登记（实际消费方为下一步的待办中心）。

## 实施结果补记（2026-11-29）

- T1/T2：`PyraminxCube.Scheduling` 单包积木（契约 + BackgroundService 调度器）落地；测试 5/5——RunOnStart 立即执行与重复调度、任务异常隔离（失败后继续轮次）、分布式锁获得执行/被占跳过、锁键含任务名、未注册锁实现时明确报错不崩
- 注册 API：`AddScheduledJobs()`（总开关/锁键前缀）→ `AddScheduledJob<TJob>()`（间隔/启用/RunOnStart/UseDistributedLock/LockExpiry）；注册清单由 Runner 启动时延迟读取（规避 HostedService 注册时序问题）
- 全量测试 47/47 全绿
- 未尽事项：Cron 表达式支持（当前仅 Interval）、任务执行指标暴露——等真实需求再加
- 实际消费方：下一步的待办中心到期扫描
