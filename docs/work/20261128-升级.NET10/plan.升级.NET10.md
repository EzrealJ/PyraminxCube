# plan · 升级.NET10

> 背景：本机只有 .NET 10 SDK（无 8.0 runtime），主线方向"跟随 LTS"——.NET 10 为当前 LTS。直接整体升级，同时解决测试环境缺 runtime 的问题。

## T1 构建配置（涉及积木块：全部）

- `Directory.Build.props`：TargetFramework → net10.0
- `Directory.Packages.props`：EF Core 全家 → 10.0.15；JwtBearer / Mvc.Testing / Extensions → 10.0.15；Test.Sdk → 18.12.0

验证：`dotnet build` 全绿。

## T2 MySQL provider 更换（涉及积木块：RBAC.EntityFrameworkCore）

- csproj：Pomelo.EntityFrameworkCore.MySql → MySql.EntityFrameworkCore 10.0.12
- `RbacEfCoreServiceCollectionExtensions`：`ServerVersion + UseMySql` → Oracle 官方 `UseMySQL(connectionString)`
- `RbacDbOptions`：删除 `MySqlVersion` 属性（破坏性变更，changes 已记）

验证：`dotnet build`；SQLite 路径（默认路径）测试不受影响。

## T3 全量回归（涉及积木块：全部）

- `dotnet test PyraminxCube.sln` 全绿（含本次 Web公共能力抽块新增测试）
- testbed 冒烟：WebApp 重新 publish（linux-x64）+ 部署镜像换 aspnet:10.0 + 登录验证

## 实施结果补记（2026-11-28）

- T1/T2 一次性通过：EF Core 全家 10.0.15、JwtBearer / Mvc.Testing / Extensions 10.0.15、Npgsql 10.0.4、MySql.EntityFrameworkCore 10.0.12、Test.Sdk 18.12.0
- T3：`dotnet test` 29/29 全绿（含 WebApp.Tests 18 条集成测试——本机首次完整跑通，此前本机无 .NET 8 runtime 无法执行）；testbed 冒烟：镜像升级 aspnet:10.0 + net10 产物重发，登录验证通过（admin / Admin@123456），Wiki 站回归正常
- 未尽事项：docs/RBAC/ 各篇若引用 .NET 8 细节，待 RBAC 块文档基准刷新时一并更新
- 追记（同日）：MySQL provider 二次切换——Oracle 官方 MySql.EntityFrameworkCore 评价不佳，改用
  `Microting.EntityFrameworkCore.MySql` 10.0.14（Pomelo 官方 fork 的社区延续版，API 与 Pomelo 完全一致，
  `MySqlVersion` 配置随之恢复）。全量测试 36/36 通过
