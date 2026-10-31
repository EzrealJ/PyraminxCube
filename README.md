# PyraminxCube
金字塔魔法 —— 搭积木式的 .NET 组件包集合

## 这是什么

PyraminxCube 不是一个单一框架，而是一组**可以自由组合的积木块（组件包）**：

- 每块积木聚焦一个功能域，独立成包、独立演进、按需取用
- 块与块之间通过抽象（Abstractions）解耦，拼装时不产生隐式依赖
- 拿几块、拼一拼，就能快速搭出一个功能完整的应用

就像金字塔魔方：由一块块独立的小积木，拼出千变万化的整体。

## 积木块清单

| 积木块 | 包 | 说明 | 状态 |
|---|---|---|---|
| 基础实体 | `PyraminxCube.Models.Abstractions` | 实体、软删除、可见性等数据抽象 | ✅ 可用 |
| 数据访问 | `PyraminxCube.Repositories.DbContext` / `.EFCore` | DbContext 与多租户契约抽象 | ✅ 基础可用 |
| 缓存 | `PyraminxCube.Cache.Abstractions` / `.Redis` | 分布式缓存抽象 + Redis 实现 | ✅ 可用 |
| 分布式锁 | `PyraminxCube.Utils`（抽象）+ `Cache.Redis`（实现） | `IDistributedLock` 及 Redis 实现 | ✅ 可用 |
| ID 生成 | `PyraminxCube.Utils` | 雪花 ID 生成器 | ✅ 可用 |
| 通用扩展 | `PyraminxCube.Extensions.Core` | 参数校验、字符串扩展 | ✅ 可用 |
| **权限（RBAC）** | `PyraminxCube.Rbac.Core` / `.EntityFrameworkCore` / `.AspNetCore` | 三层权限（API/功能/数据）+ 多租户 + 种子数据，认证闭环已通 | ✅ 第一个完整业务积木 |
| 组合示例 | `PyraminxCube.Applications.WebApp` | 把积木拼成可运行的应用：登录 → 授权 → 权限管理全链路 | ✅ 示例宿主 |

> 更多积木块（消息队列、对象存储、定时任务、搜索等）见 [docs/TECH_STACK.md](docs/TECH_STACK.md) 的后续模块规划。

## 快速拼装

```bash
git clone https://github.com/EzrealJ/PyraminxCube.git
cd PyraminxCube/src/backend

# 组合示例开箱即跑（SQLite，无需外部依赖）
dotnet run --project Applications/PyraminxCube.Applications.WebApp
# 默认种子账号：admin / Admin@123456（超级管理员）

# 集成测试（登录/401/403/超管直通/权限缓存即时生效/租户隔离）
dotnet test PyraminxCube.sln
```

## 文档

- [docs/README.md](docs/README.md) — 积木块总目录与组合指南
- [docs/TECH_STACK.md](docs/TECH_STACK.md) — 技术选型总纲（所有积木块保持一致）
- [docs/RBAC/](docs/RBAC/) — RBAC 积木块的完整设计文档与快速入门

## License

[Apache-2.0](LICENSE)
