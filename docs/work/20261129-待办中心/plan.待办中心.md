# plan · 待办中心

> 目标：个人待办管理（标题/备注/优先级/到期时间/状态流转），Scheduling 积木的第一个真实消费方。

## T1 `Todos.Core` + `.EntityFrameworkCore`（涉及积木块：Todos）

契约（状态/优先级常量、模型、ITodoService）+ 实现（实体/DbContext/服务/注册扩展，照 Ideas 模式）。

## T2 测试（涉及积木块：Todos）

CRUD、状态流转（完成/重开）、逾期筛选、多租户、分页。

## T3 宿主组合（涉及积木块：WebApp、Scheduling、RBAC）

TodosController（写操作审计埋点）；Program 注册 Todos + `AddScheduledJobs()` + `TodoOverdueScanJob`；
appsettings / K8s env 补 TodosDb；种子补 `rbac:todos:*` 权限码。

## T4 前端（涉及积木块：前端）

待办中心页（/todos）：Tab（全部/待办/进行中/已完成）+ 优先级/关键字筛选 + 列表（逾期标红、勾选完成）+ 编辑抽屉。

## T5 验证（涉及积木块：全部）

`dotnet test` 全绿 + `pnpm build`；部署冒烟：建待办（含已过期）→ 逾期筛选/标红 → 完成流转 → 审计留痕 → 扫描任务日志出现。

## 实施结果补记（2026-11-29）

- T1/T2：Todos 契约 + 实现落地；测试 6/6（CRUD/完成重开流转/逾期筛选/已完成不算逾期/排序未完成优先高优先在前/软删除与租户隔离）
- T3：TodosController（完整审计埋点 TODO/CREATE|UPDATE|COMPLETE|REOPEN|DELETE）；宿主注册 Todos 库 + `AddScheduledJobs()` + `TodoOverdueScanJob`（5 分钟间隔，扫描逾期记日志，通知渠道留后续）；K8s env `ConnectionStrings__TodosDb` 一次配好；种子补 6 个 `rbac:todos:*` 权限码
- T4：待办中心页（/todos 顶级菜单，状态 Tab + 优先级/关键字/逾期筛选 + 逾期标红 + 勾选完成）；`pnpm build` 通过
- T5 验证：全量测试 53/53 全绿；部署冒烟——过期待办 → 逾期筛选命中 → 完成/重开流转 → 审计 TODO/COMPLETE|REOPEN 留痕；调度器启动日志"定时调度启动，共 1 个任务"；浏览器走查页面渲染与逾期标红，console 零错误
- 过程中修复：① `AddScheduledJobs` 漏注册 `SchedulingOptions` 导致 Runner 构造注入失败（启动崩溃，已补单例注册）；② 宿主 csproj 初稿漏引 Scheduling 项目；③ 集成测试工厂待 Ideas/Todos 库的隔离经验延续（本次 Todos 一次配好）
- 未尽事项：逾期提醒的推送渠道（邮件/Webhook/角标）待接；任务依赖/子任务、循环任务等按需再做
