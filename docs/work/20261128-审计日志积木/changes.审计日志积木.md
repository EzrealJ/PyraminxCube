# changes 台账 · 审计日志积木

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 依赖 | 新增 | 新增积木块 `PyraminxCube.AuditLog.Core` / `.EntityFrameworkCore` 及测试项目，登记 `PyraminxCube.sln` | AuditLog |
| 接口(API) | 新增 | `IOperationLogService`：`LogAsync`（记录）/ `GetPageAsync`（分页筛选）/ `GetDetailAsync`（详情）；`AddAuditLogEntityFrameworkCore()` 注册扩展与 `AuditLogDbOptions`（配置节 `AuditLog:DbType` / `AuditLog:ConnectionString`，支持 SQLite/MySQL/SqlServer/PostgreSQL） | AuditLog |
| 数据模型(DB) | 新增 | 独立 `AuditLogDbContext` 与 `operation_logs` 表（`EnsureCreated` 建表，字段：租户/操作者/模块/动作/目标/前后数据 JSON/IP/UA/时间） | AuditLog |
| 接口(API) | 新增 | WebApp 宿主新增 `/api/auditlogs` 查询端点（分页筛选、详情，需认证） | WebApp |
| 行为(逻辑) | 新增 | 宿主用户/角色管理写操作埋点记录操作日志（含请求参数 JSON、操作者 IP / UA）；before/after 完整 diff 留后续任务 | WebApp |
