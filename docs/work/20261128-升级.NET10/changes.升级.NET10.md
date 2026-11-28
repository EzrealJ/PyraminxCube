# changes 台账 · 升级.NET10

> 类型：`接口(API)` `数据模型(DB)` `行为(逻辑)` `配置` `依赖` `破坏性变更` `发布`；动词：`新增` `修改` `废弃`

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 配置 | 修改 | 全部积木块目标框架 net8.0 → net10.0（`Directory.Build.props` 唯一改动点，跟随 LTS） | 全部 |
| 依赖 | 修改 | EF Core 全家 8.0.8 → 10.0.15（Core / Relational / Design / Sqlite / SqlServer） | Repositories、RBAC.EntityFrameworkCore |
| 依赖 | 修改 | ASP.NET Core 相关包 → 10.0.15（JwtBearer / Mvc.Testing / Extensions 系列） | 全部 |
| 依赖 | 修改 | PostgreSQL provider：Npgsql.EntityFrameworkCore.PostgreSQL 8.0.0 → 10.0.4 | RBAC.EntityFrameworkCore |
| 依赖 | 修改 | MySQL provider：Pomelo.EntityFrameworkCore.MySql 8.0.0（无 EF Core 10 配套版）→ Oracle 官方 MySql.EntityFrameworkCore 10.0.12 | RBAC.EntityFrameworkCore |
| 破坏性变更 | 废弃 | `RbacDbOptions.MySqlVersion` 配置废弃（Oracle 官方 provider 无需版本参数，自动适配服务器版本）；`Rbac:Db:MySqlVersion` 配置节失效 | RBAC.EntityFrameworkCore |
| 依赖 | 修改 | 测试框架：Microsoft.NET.Test.Sdk 17.11.1 → 18.12.0（net10 兼容） | 测试项目 |
| 依赖 | 修改 | MySQL provider 二次切换：MySql.EntityFrameworkCore 10.0.12（Oracle 官方）→ `Microting.EntityFrameworkCore.MySql` 10.0.14（Pomelo 官方 fork 的社区延续版，API 与 Pomelo 一致）；`RbacDbOptions.MySqlVersion` 配置恢复（不设则自动探测） | RBAC.EntityFrameworkCore、AuditLog.EntityFrameworkCore |
| 行为(逻辑) | 无 | 对外 HTTP 契约、数据库结构、种子数据不变；testbed 部署镜像 aspnet:8.0 → aspnet:10.0 | WebApp |
