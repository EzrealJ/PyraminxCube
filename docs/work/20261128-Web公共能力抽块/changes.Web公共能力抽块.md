# changes 台账 · Web公共能力抽块

> 类型：`接口(API)` `数据模型(DB)` `行为(逻辑)` `配置` `依赖` `破坏性变更` `发布`；动词：`新增` `修改` `废弃`

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 依赖 | 新增 | 新增积木块 `PyraminxCube.Web.Abstractions` / `PyraminxCube.Web.AspNetCore` 及配套测试项目，登记 `PyraminxCube.sln` | Web |
| 接口(API) | 新增 | `AddWebJwtAuthentication()` 注册扩展：JwtOptions 绑定 + 签名密钥启动校验 + JwtBearer 配置（含 token_type 校验）+ `JwtTokenService` 注册 | Web.AspNetCore |
| 接口(API) | 新增 | `UseExceptionHandling()` 全局异常中间件扩展随块迁入（异常→状态码映射不变） | Web.AspNetCore |
| 接口(API) | 新增 | `JwtClaimNames` claims 契约常量（user_id / tenant_id / username / is_super_admin / token_type / role_ids）与 `TokenPair` 令牌对契约，落 `Web.Abstractions` 作为签发/解析两端的单一事实来源 | Web.Abstractions |
| 依赖 | 修改 | `Rbac.AspNetCore` 新增项目依赖 `Web.Abstractions`；`HttpContextCurrentUser` 中自家签发的 claim 名改用 `JwtClaimNames` 常量（外部令牌兼容 claim 字面量保留） | RBAC.AspNetCore |
| 接口(API) | 修改 | WebApp 宿主删除 `Auth/Jwt*`、`Common/*`、`Middleware/*`，改引积木块；登录用例 DTO（LoginRequest / RefreshTokenRequest / LoginResponse）留宿主；对外 HTTP 契约（路由、响应格式、状态码）不变 | WebApp |
