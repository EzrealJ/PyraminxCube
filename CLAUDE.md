# CLAUDE.md

本文档为 Claude Code (claude.ai/code) 在本项目中工作时提供指导。

## 项目概述

**PyraminxCube** (金字塔魔法) - 搭积木式的 .NET 组件包集合：每个功能域独立成包、独立演进、按需取用，通过抽象解耦、自由组合，快速搭建功能完整的应用。RBAC 权限只是其中**第一块完整的业务积木**，不是项目的全部。

## 积木块视角（重要）

- 项目方向是"包分发 + 组合"：新功能优先做成**独立积木块**（包），而不是往现有块里堆代码
- 推荐三层切分（参照 RBAC 块）：`Xxx.Core`（抽象/契约，零基础设施依赖）→ `Xxx.EntityFrameworkCore` / `Xxx.Redis` 等（实现）→ `Xxx.AspNetCore`（宿主集成：中间件/授权/注册扩展）
- 块与块之间只依赖**别人的 Abstractions**，不依赖实现；跨块协作通过抽象接口完成
- `Applications/WebApp` 只是**组合示例宿主**（演示怎么把积木拼起来），业务能力不要写死在里面；前端 `src/frontend/` 同理是未来的组合对象
- 每块积木自带：DI 注册扩展（`AddXxx()`）、Options 配置节、必要时提供种子/默认数据与集成测试

### 当前积木清单

| 积木块 | 位置 | 说明 |
|---|---|---|
| Models.Abstractions | `src/backend/Models/` | 实体/软删除/可见性等基础抽象 |
| Repositories | `src/backend/Repositories/` | DbContext、多租户契约抽象 |
| Cache（Abstractions + Redis） | `src/backend/Cache/` | 分布式缓存抽象与 Redis 实现 |
| Utils | `src/backend/Common/PyraminxCube.Utils/` | 连接串解析、分布式锁抽象、雪花 ID |
| Extensions.Core | `src/backend/Extensions/` | 参数校验、字符串扩展 |
| **RBAC**（Core/EFCore/AspNetCore） | `src/backend/RBAC/` | 三层权限 + 多租户 + 种子数据 + 认证闭环 |
| WebApp（组合示例 + 测试） | `src/backend/Applications/` | 把上述积木拼成可运行应用的宿主 |

## 构建命令

```bash
# 构建单个项目
cd src/backend/RBAC/PyraminxCube.Rbac.Core && dotnet build

# 运行 WebApp
cd src/backend/Applications/PyraminxCube.Applications.WebApp && dotnet run

# 运行集成测试（WebApp.Tests，xUnit + WebApplicationFactory）
dotnet test src/backend/PyraminxCube.sln
```

## 架构

### 后端结构 (`src/backend/`)

```
src/backend/
├── Applications/
│   ├── PyraminxCube.Applications.WebApp/       # 组合示例宿主：拼装各积木块（RBAC、JWT 认证 Auth/、统一响应）
│   └── PyraminxCube.Applications.WebApp.Tests/ # WebApp 集成测试（xUnit + WebApplicationFactory + 内存 SQLite）
├── RBAC/                                        # RBAC 积木块（权限域）
│   ├── PyraminxCube.Rbac.Core/                 # 抽象与契约（接口、DTO、PasswordHasher）
│   ├── PyraminxCube.Rbac.EntityFrameworkCore/  # EF Core 实现（DbContext、实体、服务、种子数据 Seeding/）
│   └── PyraminxCube.Rbac.AspNetCore/           # 宿主集成（授权处理器、ICurrentUser、注册扩展）
├── Cache/                                       # 缓存积木块
│   ├── PyraminxCube.Cache.Abstractions/
│   └── PyraminxCube.Cache.Redis/
├── Repositories/                                # 数据访问积木块（DbContext/多租户契约抽象）
├── Models/                                      # 基础实体积木块（Models.Abstractions）
├── Extensions/                                  # 通用扩展积木块（Extensions.Core）
└── Common/PyraminxCube.Utils/                   # 工具积木块（连接串、分布式锁抽象、雪花 ID）
```

### 前端结构 (`src/frontend/`)

预留目录，用于未来 Vue.js 前端应用。

### RBAC 积木块设计模式

- **RBAC 权限模型**：三层权限体系
  - API 权限：通过 `[ApiPermission]` 特性进行端点级别的访问控制
  - 功能权限：按钮/UI 元素控制（树形结构，包含 MODULE/PAGE/BUTTON 类型）
  - 数据权限：通过显式调用 `.WithDataScope()` 扩展方法进行行级数据过滤
- **实体分类**：
  - `RbacEntity`：租户级实体（用户、角色、数据范围）
  - `RbacGlobalEntity`：全局实体（跨租户共享，如 ApiPermission、FeaturePermission、DataDimension）
- **多租户支持**：通过 TenantId 进行租户隔离
- **软删除**：EF Core 全局查询过滤器自动应用 `!IsDeleted` 条件

### JWT 认证

- 登录/续期：`AuthController`（`POST /api/auth/login`、`POST /api/auth/refresh`、`GET /api/auth/me[/permissions]`），令牌由 `Auth/JwtTokenService` 签发（HMAC-SHA256）
- 配置节：`Authentication:Jwt`（`Secret` 至少 32 字符、`Issuer`、`Audience`；访问令牌默认 120 分钟，刷新令牌默认 7 天）。启动时校验密钥：缺失或长度不足拒绝启动，非开发环境禁止沿用仓库内的开发默认密钥
- 令牌 claim：`user_id`、`tenant_id`、`is_super_admin`、`role_ids`、`token_type`；`OnTokenValidated` 拒绝 refresh 令牌当访问令牌使用
- 种子数据：`RbacDataSeeder` 注入内置角色（`super_admin`/`user`）、API 权限目录与默认账号 `admin`（幂等）；默认仅开发环境注入，由 `Rbac:EnableSeeding` 控制

### 集成测试 (`PyraminxCube.Applications.WebApp.Tests`)

- xUnit + `Microsoft.AspNetCore.Mvc.Testing` 的 `WebApplicationFactory`，每测试类独立内存 SQLite 库
- 覆盖：认证端点（登录/刷新/当前用户权限）、授权行为（无令牌 401 / 超管跳过校验 / 无权限 403）、权限缓存即时失效与代数防竞态、租户隔离、用户状态对权限的影响

### 文档参考

- `docs/README.md` - 积木块总目录与组合指南（先看这个）
- `docs/TECH_STACK.md` - 技术选型总纲（所有积木块与本文档保持一致）

详细 RBAC 设计文档位于 `docs/RBAC/`：
- `RBAC_Design.md` - 设计概览和原则
- `Functional_Design.md` - 功能清单
- `Database_Design.md` - 数据库表结构
- `CSharp_Implementation.md` - 后端实现细节
- `Frontend_Implementation.md` - 前端技术栈

## 重要说明

- WebApp 已完整集成 RBAC：`Program.cs` 注册 EF Core + AspNetCore 服务与 JwtBearer 认证，启动时 `EnsureCreated` 建库，并按 `Rbac:EnableSeeding`（默认仅开发环境）注入幂等种子数据
- JWT 密钥必须显式配置：`Authentication:Jwt:Secret` 缺失或长度不足 32 字符时应用拒绝启动；生产环境禁止使用仓库内的开发默认密钥
- 权限缓存即时失效：用户角色/状态变更、角色 API 权限变更后框架自动失效受影响缓存；`POST /api/PermissionCache/refresh`（需 `rbac:permission-cache:refresh` 权限）可手动刷新当前租户
- RBAC API 权限校验使用 `[ApiPermission("api:code")]` 或 `[ApiPermission]`（自动推断）
- 数据权限过滤需要显式调用：`_dbContext.Orders.WithDataScope(service, user).ToListAsync()`
- 使用 Entity Framework Core 的全局查询过滤器实现软删除
- 权限计算使用并集：用户有效权限 = 所有角色权限的合并