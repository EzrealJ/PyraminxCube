# PyraminxCube 文档中心 · 积木块目录

> PyraminxCube 是搭积木式的 .NET 组件包集合：每块积木聚焦一个功能域、独立成包、按需取用。
> 本文档是所有积木块的总目录与组合指南。

---

## 一、积木块目录

### 基础设施积木（地基）

| 积木块 | 包 | 文档 | 说明 |
|---|---|---|---|
| 基础实体 | `PyraminxCube.Models.Abstractions` | 待补 | `IEntity`、软删除、可见性、表/视图实体等数据抽象，是所有带持久化积木的地基 |
| 数据访问 | `PyraminxCube.Repositories.DbContext` / `.EFCore` | 待补 | `IDbContext` / `ITenantDbContext` 契约，多租户 DbContext 约定 |
| 通用扩展 | `PyraminxCube.Extensions.Core` | 待补 | `ArgumentCheck` 参数校验、字符串扩展 |
| 工具集 | `PyraminxCube.Utils` | 待补 | 连接串解析 `IConnectionStringResolver`、分布式锁抽象 `IDistributedLock`、雪花 ID `SnowflakeIdGenerator` |
| 缓存 | `PyraminxCube.Cache.Abstractions` / `.Redis` | 待补 | 分布式缓存与键规范化抽象 + Redis 实现（含 Redis 分布式锁实现） |
| Web 公共能力 | `PyraminxCube.Web.Abstractions` / `.AspNetCore` | 待补 | 统一响应/分页契约、JWT 认证闭环（`AddWebJwtAuthentication`）、全局异常中间件；JWT claims 契约的单一事实来源 |
| 审计日志 | `PyraminxCube.AuditLog.Core` / `.EntityFrameworkCore` | 待补 | 操作审计独立积木：`operation_logs` 追加写入、多租户隔离、SQLite/MySQL/SqlServer/PostgreSQL 可切换 |
| 点子库 | `PyraminxCube.Ideas.Core` / `.EntityFrameworkCore` | 待补 | 个人点子记录与检索：标签/状态流转、软删除、多租户隔离 |
| 定时任务 | `PyraminxCube.Scheduling` | 待补 | `IScheduledJob` + 后台调度器：Interval 驱动、任务异常隔离、分布式锁防多实例重复执行 |
| 待办中心 | `PyraminxCube.Todos.Core` / `.EntityFrameworkCore` | 待补 | 个人待办：优先级/到期时间/完成流转、逾期筛选与扫描任务、软删除、多租户隔离 |
| OIDC 提供方 | `PyraminxCube.Oidc` | 待补 | 基于 OpenIddict：PyraminxCube 作为 IdP，授权码+PKCE / client_credentials / userinfo |

### 业务积木

| 积木块 | 包 | 文档 | 说明 |
|---|---|---|---|
| **RBAC 权限** | `PyraminxCube.Rbac.Core` / `.EntityFrameworkCore` / `.AspNetCore` | [docs/RBAC/](./RBAC/) | 三层权限（API / 功能按钮 / 数据维度）、多租户、软删除、种子数据；配套 JWT 认证闭环（在 WebApp 中演示） |

### 组合示例（宿主）

| 应用 | 项目 | 说明 |
|---|---|---|
| WebApp | `Applications/PyraminxCube.Applications.WebApp`（+ `.Tests`） | 演示如何把各积木拼成可运行应用：登录 → 授权 → 权限管理全链路；集成测试即"组合验收标准" |

---

## 二、怎么拼积木

以 WebApp 为例，组合一组积木只需三步（摘自 `Program.cs`）：

```csharp
// 1. 数据积木：RBAC 的 EF Core 实现（SQLite/MySQL/SqlServer/PostgreSql 可切换）
builder.Services.AddRbacEntityFrameworkCore(options => {
    options.DbType = RbacDbType.Sqlite;
    options.ConnectionString = builder.Configuration.GetConnectionString("RbacDb")!;
});

// 2. 宿主集成积木：授权处理器、ICurrentUser、授权策略
builder.Services.AddRbacAspNetCore();

// 3. 应用层自由发挥：JWT 认证、统一响应、全局异常……
```

新积木块请遵循同样的约定：提供 `AddXxx()` 注册扩展 + Options 配置节，让宿主"一行拼上"。

---

## 三、新增积木块的开发约定

1. **三层切分**（功能复杂时）：`Xxx.Core`（抽象/契约）→ `Xxx.EntityFrameworkCore`/`Xxx.Redis`（实现）→ `Xxx.AspNetCore`（宿主集成）
2. **只依赖抽象**：块间协作走 Abstractions，不引用别人的实现包
3. **自带种子/默认数据**与幂等初始化（参照 `RbacDataSeeder`）
4. **自带集成测试**：能独立验证，也能在组合宿主中验证（参照 `WebApp.Tests`）
5. **技术选型**与 [TECH_STACK.md](./TECH_STACK.md) 总纲保持一致

---

## 四、文档导航

| 文档 | 说明 |
|---|---|
| [TECH_STACK.md](./TECH_STACK.md) | 技术选型总纲（含后续积木块规划：消息队列、对象存储、定时任务、搜索等） |
| [RBAC/](./RBAC/) | RBAC 积木块：快速入门、设计大纲、数据库设计、术语表等 8 篇 |
| [workflow/deliverables.md](./workflow/deliverables.md) | 任务交付物流水线：spec/changes/plan 规则与模板（**动代码前必读**） |
| [work/](./work/) | 任务工作区：按 `YYYYMMDD-<任务目标>/` 归档 changes/plan 台账 |
| [archive/](./archive/) | 历史归档：已废弃路线的设计文档（仅参考思路，不搬代码，入口见 [archive/2026-05-legacy-designs/](./archive/2026-05-legacy-designs/)） |

## 五、登记册：文档基准与回流

> 口径：**积木块现状 = 该块文档 + 基准 commit 之后的未回流 changes**（changes 台账在 [work/](./work/)）。

| 积木块 | 文档 | 文档基准 |
|---|---|---|
| Models.Abstractions | 待补 | 未建档 |
| Repositories（.DbContext / .EFCore） | 待补 | 未建档 |
| Extensions.Core | 待补 | 未建档 |
| Utils | 待补 | 未建档 |
| Cache（.Abstractions / .Redis） | 待补 | 未建档 |
| **RBAC** | [RBAC/](./RBAC/)（8 篇） | `dd11f6a`（2026-10-31） |
| Web | 待补 | 未建档（2026-11-28 抽块新增，见 [work/20261128-Web公共能力抽块/](./work/20261128-Web公共能力抽块/)） |
| AuditLog | 待补 | 未建档（2026-11-28 新增，见 [work/20261128-审计日志积木/](./work/20261128-审计日志积木/)） |
| Ideas | 待补 | 未建档（2026-11-29 新增，见 [work/20261129-点子库模块/](./work/20261129-点子库模块/)） |
| Scheduling | 待补 | 未建档（2026-11-29 新增，见 [work/20261129-定时任务积木/](./work/20261129-定时任务积木/)） |
| Todos | 待补 | 未建档（2026-11-29 新增，见 [work/20261129-待办中心/](./work/20261129-待办中心/)） |
| Oidc | 待补 | 未建档（2026-11-29 新增，见 [work/20261129-OIDC提供方积木/](./work/20261129-OIDC提供方积木/)） |

任务完结时（流程见 [workflow/deliverables.md](./workflow/deliverables.md) §完结回流）：若 changes 含形态类变更（新增能力 / 接口形态变化），更新对应块文档并**刷新基准 commit**；未回流的 changes 行即为该块的"文档欠账"。

> 各积木块文档陆续补充中；新积木块落地时在本登记册建档（挂链接 + 记基准）。
