# plan · 审计日志积木

> 目标：独立的审计日志积木块 `PyraminxCube.AuditLog.*`，不依赖 RBAC（比业务积木更基础设施化）；
> 功能蓝本来自 docs/archive/2026-05-legacy-designs 的旧线审计日志设计（实体字段、服务契约）。

## T1 `AuditLog.Core`（涉及积木块：AuditLog）

新建 `src/backend/AuditLog/PyraminxCube.AuditLog.Core/`（纯契约，零依赖）：

- `Models/`：`OperationLogEntry`（写入）、`OperationLogListItem`、`OperationLogDetail`、`OperationLogQuery`（筛选：模块/动作/操作者/时间范围）
- `IOperationLogService.cs`：`LogAsync` / `GetPageAsync` / `GetDetailAsync`

验证：`dotnet build`。

## T2 `AuditLog.EntityFrameworkCore`（涉及积木块：AuditLog）

新建 `src/backend/AuditLog/PyraminxCube.AuditLog.EntityFrameworkCore/`：

- `Entities/OperationLog.cs`（自备审计字段，不复用 RbacEntity）
- `AuditLogDbContext` + 实体配置
- `OperationLogService` 实现（分页筛选）
- `AuditLogDbOptions`（`AuditLogDbType` 枚举 + 连接串）与 `AddAuditLogEntityFrameworkCore()`（provider switch 照 RBAC 模式：Sqlite / MySql(MySql.EntityFrameworkCore) / SqlServer / Npgsql）

验证：`dotnet build`。

## T3 测试（涉及积木块：AuditLog）

新建 `PyraminxCube.AuditLog.EntityFrameworkCore.Tests`：SQLite 内存库覆盖写入 / 分页 / 筛选 / 详情 / 多租户隔离。

验证：`dotnet test`。

## T4 宿主组合（涉及积木块：WebApp）

- Program.cs：注册 AuditLog（SQLite `Data Source=auditlog.db`）+ 启动 `EnsureCreated`
- 新增 `Controllers/AuditLogsController`（查询 API）
- `UsersController` / `RolesController` 写操作埋点（注入 `IOperationLogService`，记录请求参数 JSON + IP / UA）

验证：`dotnet test` + WebApp.Tests 回归。

## T5 冒烟（涉及积木块：全部）

- 本地起宿主：登录 → 创建用户 → 查 `/api/auditlogs` 看到记录
- testbed：重新 publish + rsync + 登录冒烟

## 实施结果补记（2026-11-28）

- T1-T4 全部完成：AuditLog.Core（契约）/ .EntityFrameworkCore（实现）/ .Tests 三个项目，sln 已登记
- 独立 `AuditLogDbContext` + `operation_logs` 表（多租户隔离、追加写入、索引 TenantId+CreateTime）；`LogAsync` 写入失败吞错仅记日志，不阻断业务
- 宿主组合：`AuditLogsController`（/api/auditlogs 分页筛选 + 详情）、Users/Roles 控制器 13 处写操作埋点、`BaseController.WriteAuditAsync` 统一出口（IP/UA/操作者取自令牌 claims）
- 敏感数据保护：审计内容逐字段挑选，`CreateUserRequest.Password` / `ResetPasswordRequest.NewPassword` 确认不入库
- RBAC 种子 `ApiPermissionCatalog` 新增 `rbac:audit-logs:list` / `rbac:audit-logs:detail`（普通角色可被授权，super_admin 直通）
- 测试：AuditLog.Tests 7 条 + 全量 36/36 全绿；testbed 冒烟：创建用户 → 审计含操作者/模块/动作/目标/IP，详情含 afterData（无密码）与 UserAgent，删除动作同样入账
- 实施中修的部署问题：testbed 部署清单补 `ConnectionStrings__AuditLogDb=Data Source=/data/auditlog.db`（否则审计库落只读挂载导致启动崩溃）；一次全量测试 4 条失败为首次运行抖动，连续两遍全量 36/36 稳定全绿
- 未尽事项：before/after 完整 diff（对比视图）留后续任务；Web 管理端展示归任务 3「菜单与前端宿主」；AuditLog 块文档未编写（登记册记"待补"）
