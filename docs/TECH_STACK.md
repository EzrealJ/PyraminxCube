# PyraminxCube 技术选型总纲

> PyraminxCube（金字塔魔法）是搭积木式的 .NET 组件包集合：每个功能域独立成包、可自由组合以快速搭建功能（见 [docs/README.md](./README.md) 积木块目录）。
> 本文档定义**所有积木块共同遵守**的技术决策；某块积木的专属选型写在它自己的文档里（如 [docs/RBAC/](./RBAC/)）。

---

## 1. 技术栈总览

```
┌─────────────────────────────────────────────────────────────────────────┐
│                           PyraminxCube 技术栈                           │
├─────────────────────────────────────────────────────────────────────────┤
│  后端 (.NET)                                                            │
│  ├─ 框架        │  .NET 10 + ASP.NET Core（跟随 LTS 升级）              │
│  ├─ ORM         │  EF Core 10 + Dapper                                  │
│  ├─ 认证        │  JWT Bearer                                           │
│  ├─ 缓存        │  MemoryCache + Redis (StackExchange.Redis)            │
│  ├─ 日志        │  Microsoft.Extensions.Logging + Serilog               │
│  ├─ 配置        │  Options 模式 + IConfiguration                        │
│  └─ API 文档    │  Swashbuckle (OpenAPI)                                │
├─────────────────────────────────────────────────────────────────────────┤
│  前端 (Vue)                                                             │
│  ├─ 框架        │  Vue 3.4+ + TypeScript 5.x                            │
│  ├─ UI 库       │  Ant Design Vue 4.x                                   │
│  ├─ 构建        │  Vite 5.x                                             │
│  ├─ 状态        │  Pinia 2.x                                            │
│  ├─ 路由        │  Vue Router 4.x                                       │
│  ├─ HTTP        │  Axios                                                │
│  ├─ 工具        │  lodash-es, dayjs                                     │
│  └─ 代码规范    │  ESLint + Prettier                                    │
└─────────────────────────────────────────────────────────────────────────┘
```

---

## 2. 后端技术选型

### 2.1 核心框架

| 选择 | 版本 | 说明 |
|------|------|------|
| **.NET** | 10 | 目标运行时（`src/backend/Directory.Build.props` 统一定义，LTS） |
| **ASP.NET Core** | 10 | Web 框架 |

**理由**：
- .NET 10 是当前 LTS，各积木块统一目标框架，避免组合时 TFM 冲突
- 后续随 LTS 升级（升级时改 `Directory.Build.props` 一处即可）

---

### 2.2 数据访问

| 组件 | 选择 | 说明 |
|------|------|------|
| **主 ORM** | EF Core 8 | 负责 CRUD、复杂查询、迁移 |
| **辅助** | Dapper | 性能敏感场景，高频小查询 |
| **数据库** | SQL Server（默认） | 兼容 MySQL、PostgreSQL |

**理由**：
- EF Core 生产力高，复杂查询和关联易处理
- Dapper 补充性能敏感场景，避免 ORM 性能陷阱
- 两者组合是业界常见做法

---

### 2.3 认证授权

| 组件 | 选择 | 说明 |
|------|------|------|
| **认证** | JWT Bearer | 无状态，适合分布式 |
| **授权** | Policy + Handler | ASP.NET Core 内置 |
| **密码** | PBKDF2 | 内置安全实现 |

**理由**：
- JWT 是行业标准，无状态易扩展
- ASP.NET Core 授权框架强大，配合 RBAC 灵活
- 不重复造轮子

---

### 2.4 缓存

| 场景 | 选择 | 说明 |
|------|------|------|
| **本地缓存** | MemoryCache | 单机场景 |
| **分布式缓存** | Redis | 集群场景，使用 StackExchange.Redis |

**理由**：
- MemoryCache 开箱即用，性能好
- Redis 是分布式缓存事实标准

---

### 2.5 日志

| 组件 | 选择 | 说明 |
|------|------|------|
| **日志框架** | Serilog | 结构化日志，输出到控制台/文件 |
| **日志级别** | appsettings.json 配置 | 运行时可调 |

**理由**：
- Serilog 是 .NET 最流行的日志库
- 结构化日志便于排查问题

---

### 2.6 API 文档

| 组件 | 选择 | 说明 |
|------|------|------|
| **API 文档** | Swashbuckle | 自动生成 OpenAPI 文档 |
| **UI** | Swagger UI | 在线调试接口 |

**理由**：
- ASP.NET Core 内置支持
- 前后端分离开发必备

---

## 3. 前端技术选型

### 3.1 核心框架

| 组件 | 选择 | 版本 | 说明 |
|------|------|------|------|
| **框架** | Vue | 3.4+ | Composition API |
| **语言** | TypeScript | 5.x | 类型安全 |
| **构建** | Vite | 5.x | 开发体验快 |

**理由**：
- Vue 3 是当前主流，Composition API 组织代码灵活
- TypeScript 保障代码质量
- Vite 开发体验极佳

---

### 3.2 UI 库

| 组件 | 选择 | 版本 | 说明 |
|------|------|------|------|
| **UI 框架** | Ant Design Vue | 4.x | 企业级组件库 |
| **图标** | @ant-design/icons-vue | 7.x | 配套图标库 |

**理由**：
- Ant Design Vue 是国内企业后台首选
- Tree、Transfer、Table 组件成熟，适合 RBAC 场景
- 组件设计规范，风格统一

---

### 3.3 状态管理

| 组件 | 选择 | 版本 | 说明 |
|------|------|------|------|
| **状态管理** | Pinia | 2.x | Vue 3 官方推荐 |
| **持久化** | pinia-plugin-persistedstate | 可选 | 状态持久化 |

**理由**：
- Pinia 是 Vue 3 官方推荐，比 Vuex 轻量
- API 简洁，TypeScript 支持好

---

### 3.4 HTTP 请求

| 组件 | 选择 | 说明 |
|------|------|------|
| **HTTP 客户端** | Axios | 拦截器、请求/响应统一处理 |
| **认证头** | Bearer Token | 与后端 JWT 对应 |

**理由**：
- Axios 是 Vue 生态事实标准
- 拦截器机制方便统一处理 Token、错误

---

### 3.5 代码规范

| 工具 | 说明 |
|------|------|
| **ESLint** | 代码检查 |
| **Prettier** | 代码格式化 |
| **stylelint** | CSS 格式化（可选） |

**理由**：
- 团队协作必备，保持代码风格统一
- 可配合 Git Hooks 强制执行

---

## 4. 架构模式

### 4.1 应用架构

```
单体应用（Monolithic）
┌──────────────────────────────────────────────────────────────┐
│                      Web Application                          │
├──────────────────────────────────────────────────────────────┤
│  Controllers (API层)                                          │
│       ↓                                                        │
│  Services (业务层)                                            │
│       ↓                                                        │
│  Repositories (数据访问层)                                    │
│       ↓                                                        │
│  DbContext (EF Core) + Dapper                                 │
└──────────────────────────────────────────────────────────────┘
```

**原则**：
- 分层清晰：Controller → Service → Repository
- 依赖方向：Controller → Service → Repository
- 单一职责：每个类只做一件事

---

### 4.2 项目结构（积木块布局）

```
src/
├── backend/                                        # 每个顶层目录 = 一块积木
│   ├── Applications/                               # 组合示例宿主（怎么拼积木的样板）
│   │   ├── PyraminxCube.Applications.WebApp/
│   │   └── PyraminxCube.Applications.WebApp.Tests/
│   ├── RBAC/                                       # RBAC 积木块（三层切分的标准样板）
│   │   ├── PyraminxCube.Rbac.Core/                 #   抽象与契约
│   │   ├── PyraminxCube.Rbac.EntityFrameworkCore/  #   EF Core 实现
│   │   └── PyraminxCube.Rbac.AspNetCore/           #   宿主集成
│   ├── Cache/                                      # 缓存积木块
│   │   ├── PyraminxCube.Cache.Abstractions/
│   │   └── PyraminxCube.Cache.Redis/
│   ├── Repositories/                               # 数据访问契约积木块
│   ├── Models/                                     # 基础实体抽象积木块
│   ├── Extensions/                                 # 通用扩展积木块
│   ├── Common/PyraminxCube.Utils/                  # 工具积木块（锁/雪花ID/连接串）
│   └── Project/project.props                       # 全部积木统一 TFM 与公共属性
│
└── frontend/                                       # 预留：前端积木（Vue 3 组合式）
```

**说明**：
- 后端按**积木块**分目录，块内复杂时再分 Core / 实现 / AspNetCore 三层
- 块与块之间只依赖 Abstractions，宿主（Applications）负责拼装
- 前端同样按积木化组织（api/components/views/stores 等功能分包）

---

### 4.3 依赖注入

| 层级 | 注册方式 |
|------|---------|
| **接口** | `services.AddScoped<IPermissionService, PermissionService>()` |
| **瞬时** | `services.AddTransient<IEmailService, EmailService>()` |
| **单例** | `services.AddSingleton<IConfigService, ConfigService>()` |

**原则**：
- 接口 + 实现分离，便于单元测试
- 尽量使用 Scoped，保持请求内实例一致

---

## 5. 安全策略

### 5.1 认证

| 项目 | 策略 |
|------|------|
| **认证方式** | JWT Bearer Token |
| **Token 存储** | HttpOnly Cookie（推荐）或 LocalStorage |
| **Token 有效期** | Access Token: 2小时，Refresh Token: 7天 |
| **密码加密** | PBKDF2 + Salt |

### 5.2 授权

| 项目 | 策略 |
|------|------|
| **RBAC** | 基于角色，权限精确到 API/按钮/数据 |
| **超级管理员** | 跳过所有权限校验 |
| **数据权限** | 显式调用，不自动附加 |

### 5.3 防护

| 威胁 | 防护措施 |
|------|---------|
| **XSS** | Vue 自动转义，输出前注意 |
| **CSRF** | AntiForgery Token |
| **SQL 注入** | 参数化查询（EF Core 默认） |
| **暴力破解** | 登录失败次数限制 |

---

## 6. 部署方案

### 6.1 开发环境

```
后端：dotnet run（VS Code / Rider / Visual Studio）
前端：npm run dev（Vite 热更新）
数据库：SQL Server Developer / Docker
```

### 6.2 生产环境

| 方式 | 说明 |
|------|------|
| **传统部署** | 后端编译发布 + 前端构建 Nginx 托管 |
| **Docker** | 前后端分离容器，docker-compose 编排 |

**推荐**：Docker 一把梭，方便快捷。

---

## 7. 开发工作流

### 7.1 代码管理

| 工具 | 说明 |
|------|------|
| **Git** | 版本控制 |
| **分支策略** | Git Flow 或 Trunk-Based |

### 7.2 代码质量

| 工具 | 说明 |
|------|------|
| **后端** | Rider/Resharper 内置检查 |
| **前端** | ESLint + Prettier |
| **提交** | Commitlint 规范提交信息 |

---

## 8. 文档体系

```
docs/
├── README.md                      # 积木块总目录与组合指南（文档入口）
├── TECH_STACK.md                  # 技术选型总纲（本文件，所有积木块遵守）
└── RBAC/                          # RBAC 积木块专属文档
    ├── README.md                  #   设计大纲（快速回顾）
    ├── QuickStart.md              #   快速入门
    ├── Glossary.md                #   术语表
    ├── RBAC_Design.md             #   完整设计
    ├── Database_Design.md         #   数据库设计
    └── ...
```

> 新积木块落地时：在 `docs/` 下建同名目录存放专属文档，并在 `docs/README.md` 的积木目录挂链接。

---

## 9. 后续积木块技术参考

新积木块按此表选型，落地时在 `docs/README.md` 积木目录登记：

| 积木块 | 推荐技术 | 现状 |
|------|---------|------|
| **缓存** | MemoryCache / Redis | ✅ 已有（Cache.*） |
| **分布式锁** | RedLock + Redis | ✅ 已有（Utils 抽象 + Cache.Redis 实现） |
| **ID 生成** | 雪花 ID | ✅ 已有（Utils.SnowflakeId） |
| **消息队列** | RabbitMQ / MassTransit | 规划中 |
| **搜索** | Elasticsearch | 规划中 |
| **对象存储** | MinIO / 阿里云 OSS | 规划中 |
| **定时任务** | Quartz.NET / Hangfire | 规划中 |
| **操作/登录日志** | （审计域积木） | 规划中（RBAC 文档 §7 遗留） |

---

## 10. 关键决策记录

| 日期 | 决策 | 理由 |
|------|------|------|
| 2026-04-25 | .NET 10 | 最新主版本，性能最优 |
| 2026-04-25 | Ant Design Vue 4.x | 国内企业后台主流，组件成熟 |
| 2026-04-25 | 单体架构 | 简化部署，按需取用包 |
| 2026-04-25 | JWT 认证 | 无状态，易扩展 |
| 2026-04-25 | EF Core + Dapper | 生产力 + 性能兼顾 |
| 2026-10-31 | 目标框架统一为 .NET 8（`project.props`） | 积木块组合时 TFM 必须一致；.NET 8 为当前 LTS（修正原文档与代码不符的 .NET 10 表述） |
| 2026-10-31 | 项目定位明确为"搭积木式组件包集合" | RBAC 是第一块业务积木，不是项目全部；新功能优先独立成块（见 docs/README.md 开发约定） |
| 2026-11-28 | 目标框架升级为 .NET 10（`Directory.Build.props`）；MySQL provider 选用 `Microting.EntityFrameworkCore.MySql`（Pomelo 官方 fork 的社区延续版，紧跟 .NET 发布周期） | .NET 10 为当前 LTS；Pomelo 母项目未跟进 EF Core 10，Oracle 官方 provider 质量不佳，Microting 作为 Pomelo 的快速跟进分支 API 完全兼容 |

---

## 相关文档

| 文档 | 说明 |
|------|------|
| [docs/README.md](./README.md) | 积木块总目录与组合指南（文档入口） |
| [docs/RBAC/](./RBAC/) | RBAC 积木块文档 |
| [仓库 README](../README.md) | 项目介绍与快速拼装 |