# AGENTS.md

面向 AI 编码代理（Claude Code / Codex / ZCode 等）的入口文档，采用渐进式披露：本文件只做定位、硬规则与路由，细节按需读对应文档。人类协作者从 [README.md](README.md) 进入。

## 项目定位

**PyraminxCube** —— 搭积木式的 .NET 10 组件包集合：每个功能域独立成包（积木块）、独立演进、按需取用；块间只依赖 Abstractions，通过组合搭建完整应用。RBAC 只是第一块完整业务积木，不是项目全部。

方向铁律：**新功能优先做成独立积木块，而不是往现有块里堆代码。**

## 常用命令（在 `src/backend/` 下执行）

| 动作 | 命令 |
|---|---|
| 构建 | `dotnet build PyraminxCube.sln` |
| 运行组合示例 | `dotnet run --project Applications/PyraminxCube.Applications.WebApp`（SQLite；种子账号 admin / Admin@123456） |
| 测试 | `dotnet test PyraminxCube.sln` |
| 打包冒烟 | `dotnet pack PyraminxCube.sln -c Release -o artifacts/packages` |
| 格式校验 | `dotnet format PyraminxCube.sln --verify-no-changes` |

## 积木块导览

| 积木块 | 位置（src/backend/） | 一句话 |
|---|---|---|
| Models.Abstractions | `Models/` | 实体/软删除/可见性抽象，持久化积木的地基 |
| Repositories（.DbContext/.EFCore） | `Repositories/` | DbContext 与多租户契约及 EF Core 实现 |
| Cache（.Abstractions/.Redis） | `Cache/` | 分布式缓存抽象 + Redis 实现（含分布式锁） |
| Utils | `Common/PyraminxCube.Utils/` | 连接串解析、IDistributedLock 抽象、雪花 ID |
| Extensions.Core | `Extensions/` | ArgumentCheck 参数校验、字符串扩展 |
| RBAC（Core/EFCore/AspNetCore） | `RBAC/` | 三层权限 + 多租户 + 软删除 + 种子数据 |
| AuditLog（Core/EFCore） | `AuditLog/` | 操作审计：独立库、追加写入、多租户隔离，写失败不阻断业务；宿主 /api/auditlogs 查询 |
| Ideas（Core/EFCore） | `Ideas/` | 点子库：标题/内容/标签/状态流转，独立库、软删除、多租户；宿主 /api/Ideas |
| Scheduling | `Scheduling/` | 轻量定时任务：`AddScheduledJob<T>()` 注册 IScheduledJob，Interval 驱动，Redis 分布式锁防多实例重复执行 |
| Todos（Core/EFCore） | `Todos/` | 待办中心：优先级/到期时间/状态流转，独立库、软删除、多租户；宿主 /api/Todos + 逾期扫描任务 |
| Oidc | `Oidc/` | OIDC 提供方（OpenIddict）：PyraminxCube 作为 IdP，授权码+PKCE / client_credentials / userinfo，供其他应用接入登录 |
| 管理端前端（rbac-admin） | `../../frontend/rbac-admin/`（仓库级） | Vue3 + Ant Design Vue：JWT 登录、动态菜单（tree/enabled）、用户/角色/菜单/审计日志管理页 |
| Web（Abstractions/AspNetCore） | `Web/` | 统一响应/分页契约、JWT 认证闭环（AddWebJwtAuthentication）、全局异常中间件、claims 契约常量 |
| WebApp（示例宿主 + Tests） | `Applications/` | 组合示例；集成测试即组合验收标准 |

三层切分约定：`Xxx.Core`（契约，零基础设施依赖）→ `Xxx.EntityFrameworkCore` / `Xxx.Redis`（实现）→ `Xxx.AspNetCore`（宿主集成）。JWT 签发与 ICurrentUser 解析的 claims 契约统一在 `Web.Abstractions.JwtClaimNames`，两端不得各自写字面量。

## 硬规则

1. 简体中文交流与写文档
2. Commit 用 Conventional Commits（feat/fix/docs/refactor/test/chore），一行说清"哪个积木块 + 什么变更"
3. 块间只依赖 Abstractions，禁止引用别的块的实现包；新积木自带 `AddXxx()` 注册扩展 + Options + 必要时幂等种子 + 测试
4. 新积木块、跨块改动、对外接口变更（public API / 配置节 / 包依赖）：**动手前先走 [docs/workflow/deliverables.md](docs/workflow/deliverables.md)**，落 changes + plan 基线再写代码
5. NuGet 依赖版本只写在 `src/backend/Directory.Packages.props`（CPM），csproj 不写版本号
6. 公共构建约定（TFM / Nullable / 包元数据）只在 `src/backend/Directory.Build.props`，csproj 不重复声明
7. 新增/删除/移动项目或目录：同步 `PyraminxCube.sln`、[docs/README.md](docs/README.md) 登记册、本文件导览，三处一起改
8. 根目录增删文件必须同步本文件

## 按需入口（触发条件 → 必读）

| 触发条件 | 入口 |
|---|---|
| 新增积木块 | [docs/README.md](docs/README.md) §三 开发约定 + [docs/TECH_STACK.md](docs/TECH_STACK.md) 选型总纲 |
| 任务立项 / 写 changes / plan | [docs/workflow/deliverables.md](docs/workflow/deliverables.md) + [docs/workflow/templates/](docs/workflow/templates/) |
| 改 RBAC 块 | [docs/RBAC/RBAC_Design.md](docs/RBAC/RBAC_Design.md)；涉及实现细节再看 CSharp_Implementation.md / Database_Design.md |
| 认证 / JWT / 统一响应 / 异常处理 | Web 块：契约在 `Web/PyraminxCube.Web.Abstractions/`，实现在 `Web/PyraminxCube.Web.AspNetCore/` |
| 加 / 升级 NuGet 依赖 | `src/backend/Directory.Packages.props`（EF Core 全家统一补丁版本） |
| 打包 / 发版 | `src/backend/Directory.Build.props`（版本号 0.1.0 起步）+ CI pack job |
| 组合示例怎么拼 | [docs/README.md](docs/README.md) §二 |
| 查历史任务变更 | [docs/work/](docs/work/) 下按任务目录检索 changes/plan |

## 读取边界

- `docs/RBAC/` 共 8 篇：按需读对应篇，默认不全量加载
- `docs/work/`：只检索与当前任务相关的目录，不全量加载
- `docs/TECH_STACK.md`：仅在技术选型 / 新增积木时读
- `bin/`、`obj/`、`artifacts/`：一律不读

## 维护说明

- 本文件 ≤ 120 行，放不下的下沉到 docs/ 对应文档，这里只留路由
- 本文件已替代 CLAUDE.md（AGENTS.md 是跨工具标准），旧内容已分流至 docs/ 与本文件
- 积木清单 / 目录结构变更时：README.md、docs/README.md、本文件三处同步
