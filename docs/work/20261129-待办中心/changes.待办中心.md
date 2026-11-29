# changes 台账 · 待办中心

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 依赖 | 新增 | 新增积木块 `PyraminxCube.Todos.Core` / `.EntityFrameworkCore` 及测试项目，登记 `PyraminxCube.sln` | Todos |
| 数据模型(DB) | 新增 | 独立 `TodosDbContext` 与 `todos` 表（标题/备注/状态/优先级/到期时间/完成时间/软删除/多租户），`AddTodosEntityFrameworkCore()` | Todos |
| 接口(API) | 新增 | `ITodoService`：Create / Update / Complete / Reopen / Delete / GetPagedList（状态/优先级/关键字/逾期筛选）；宿主 `/api/Todos`，写操作审计埋点 | Todos、WebApp |
| 行为(逻辑) | 新增 | 宿主注册 Scheduling：`TodoOverdueScanJob`（每 5 分钟分布式锁扫描逾期任务，通知渠道留后续）；查询返回 IsOverdue 计算字段 | WebApp、Todos、Scheduling |
| 接口(API) | 新增 | 管理端"待办中心"页（/todos，顶级菜单）：状态 Tab 筛选 + 优先级/关键字 + 列表（逾期标红）+ 编辑抽屉 | 前端 |
