# plan · Web公共能力抽块

> 目标：把 WebApp 宿主内的统一响应、JWT 认证、全局异常抽成独立积木块 `PyraminxCube.Web.*`，宿主只保留登录用例编排与 Controllers。
> 顺序按 Abstractions → 实现 → 跨块改造 → 组合示例与测试。

## T1 `Web.Abstractions`（涉及积木块：Web）

新建 `src/backend/Web/PyraminxCube.Web.Abstractions/`（纯类库，零依赖）：

- `ApiResponse<T>` / `ApiResponse`：统一响应（自 WebApp/Common 迁入，命名空间改 `PyraminxCube.Web.Abstractions`）
- `PagedResponse<T>`：分页响应（迁入）
- `ForbiddenException`：403 业务异常（迁入）
- `JwtClaimNames`：JWT claims 契约常量 + `TokenType` 值常量（新增，签发端与解析端共用）
- `TokenPair`：访问/刷新令牌对（自 WebApp/AuthDtos 迁入）

验证：`dotnet build` 通过。

## T2 `Web.AspNetCore`（涉及积木块：Web）

新建 `src/backend/Web/PyraminxCube.Web.AspNetCore/`：

- `JwtOptions`（迁入）、`JwtTokenService`（迁入，claim 名改用 `JwtClaimNames`）
- `JwtServiceCollectionExtensions.AddWebJwtAuthentication(services, configuration, environment)`：JwtOptions 绑定 + `ValidateJwtOptions` 密钥启动校验（原 Program.cs 内联逻辑）+ JwtBearer 配置（`OnTokenValidated` 校验 token_type=access）+ `JwtTokenService` 注册
- `ExceptionHandlingMiddleware` + `UseExceptionHandling()`（迁入，映射规则不变）

验证：`dotnet build` 通过。

## T3 `RBAC.AspNetCore` 跨块改造（涉及积木块：RBAC）

- csproj 新增项目引用 `Web.Abstractions`
- `HttpContextCurrentUser`：自家签发的 claim（user_id / tenant_id / username / is_super_admin / role_ids）改用 `JwtClaimNames` 常量；`sub` / `tid` / `name` 等外部兼容 claim 保留字面量

验证：`dotnet build` 通过。

## T4 WebApp 宿主改造（涉及积木块：WebApp）

- 删除 `Auth/JwtOptions.cs`、`Auth/JwtTokenService.cs`、`Common/`、`Middleware/`
- `AuthDtos.cs` 缩减为登录用例 DTO（LoginRequest / RefreshTokenRequest / LoginResponse），`TokenPair` 改引积木块
- `Program.cs`：内联 JWT 配置与 `ValidateJwtOptions` 替换为 `AddWebJwtAuthentication(...)`
- `BaseController` 与各 Controllers：`using` 改指 `PyraminxCube.Web.Abstractions`

验证：`dotnet build` + `WebApp.Tests` 集成测试全绿。

## T5 `Web.AspNetCore.Tests`（涉及积木块：Web）

- JWT 签发往返：claims 内容、token_type 区分、有效期
- 异常映射：Argument/Forbidden/KeyNotFound/未匹配 → 状态码与 camelCase 响应体

验证：`dotnet test PyraminxCube.sln` 全绿；testbed 冒烟（重新 publish + rsync + 登录）。

## 实施结果补记（2026-11-28）

- T1-T5 全部完成：新增 `PyraminxCube.Web.Abstractions` / `Web.AspNetCore` / `Web.AspNetCore.Tests` 三个项目并登记 sln
- claims 契约收敛至 `Web.Abstractions.JwtClaimNames` / `JwtTokenTypes`；`RBAC.AspNetCore.HttpContextCurrentUser` 改用常量（sub/tid/name 等外部兼容 claim 字面量保留）
- 宿主瘦身：`Auth/` 仅剩登录用例 DTO，`Common/`、`Middleware/` 目录删除；Program.cs 的 JWT 内联配置与密钥校验替换为 `AddWebJwtAuthentication()`
- 测试：Web.AspNetCore.Tests 11 条（JWT 往返 5 + 异常映射 6）+ WebApp.Tests 18 条集成回归全绿（.NET 10）；testbed 登录冒烟通过
- 实施中微调：异常中间件序列化加 `UnsafeRelaxedJsonEscaping`（.NET 10 默认把中文转义为 \uXXXX，统一改 UTF-8 直出）
- 未尽事项：Web 块文档未编写（docs/README.md 登记册暂记"待补"）；实施依赖同日的"升级.NET10"任务先落（本机无 .NET 8 runtime，测试环境随升级解决）
