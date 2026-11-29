# plan · OIDC 提供方积木

> 目标：让 PyraminxCube 自己成为 IdP——给其他方发身份（"使用 PyraminxCube 登录"），给自己登录也可走标准 OIDC。
> 基于成熟标准件 OpenIddict 封装成积木，不自研协议。

## T1 积木骨架（涉及积木块：Oidc）

OpenIddict NuGet 引入（CPM）；三实体（Application/Authorization/Token，继承 OpenIddict 框架基类）+
独立 `OidcDbContext`；`AddOidcProvider()` 注册扩展（core/server/validation 三段配置，开发证书）。

## T2 端点与交互（涉及积木块：Oidc、WebApp）

- `/connect/authorize`（passthrough）：会话 cookie 有效 → 构造 principal 签发授权码；
  无会话 → 302 前端登录页（带 returnUrl）
- `/api/oidc/session`：内部 JWT（Bearer）验证 → 签发 OP 签名会话 cookie（短期）→ 前端再跳 authorize
- `/connect/token`（OpenIddict 托管）：code / refresh_token / client_credentials
- `/connect/userinfo`：从 access token principal 返回 sub/name/email
- 种子：demo 机密客户端（client_credentials）+ demo 公开 SPA 客户端（授权码+PKCE）

## T3 测试（涉及积木块：Oidc）

client_credentials 全流程（token 端点拿 access token → userinfo）；
公开客户端授权码+PKCE 流程（集成测试直发 authorize + 模拟会话）；客户端种子幂等。

## T4 验证与登记（涉及积木块：全部）

`dotnet test` 全绿；部署冒烟：discovery 文档（.well-known/openid-configuration）、client_credentials 取令牌、
userinfo 回显；AGENTS.md / docs/README.md 登记。

## 实施结果补记（2026-11-29）

- T1：`PyraminxCube.Oidc` 单包积木落地（OpenIddict 7.9）。**7.0 的重大变化踩坑记录**：① 默认实体不再是三参泛型基类，直接用自带的 `OpenIddictEntityFrameworkCoreApplication` 等具体类 + `UseOpenIddict()`（`ReplaceDefaultEntities<long>()` 与之不匹配会报 DbSet 不在模型中，已移除）；② `Enable*Flow()` 方法整体移除，**支持的流程由客户端注册的 GrantTypes 权限驱动**；③ `Allow*Flow()`（原 Enable*Flow）、`SetUserInfoEndpointUris` / `EnableUserInfoEndpointPassthrough`（Userinfo → UserInfo 大写）、`RedirectUris` 元素变 `Uri`；④ ASP.NET Core 集成扩展的命名空间移至 `Microsoft.AspNetCore`（`GetOpenIddictServerRequest` 等，反射探针定位）
- T2：authorize（passthrough：会话 cookie 有效 → 发授权码；无会话 → 302 前端登录页带 returnUrl）/ token（code/refresh/client_credentials）/ userinfo 三端点 + `/api/oidc/session` 会话桥（内部 JWT → OP 签名 cookie）+ 客户端种子（demo-service 机密客户端，幂等）
- T3：集成测试 4/4——discovery 声明完整、JWKS 可用、client_credentials 全流程（取令牌 → userinfo 回显 sub）、错误密钥 401
- T4：testbed 部署实测——discovery（issuer/grant_types/userinfo 端点）、client_credentials 取令牌、userinfo 实调、错误密钥 401、密码登录无回归；`Oidc__Issuer` 配置为外部地址（http://192.168.28.50:30522）；测试覆盖 `DisableTransportSecurityRequirement`（局域网 http 必需）
- 未尽事项：**容器/非开发环境用临时密钥（重启后已发放令牌失效），生产必须换持久化 X.509 证书**；授权码交互式流程的浏览器端到端（需要接入的第三方应用演示）与 ExternalIdentityService 单测；Transport 安全豁免生产必须收紧（走 TLS + ForwardedHeaders）

## OpenIddict 7 集成备忘

| 主题 | 7.x 写法 |
|---|---|
| 实体 | 用自带的 `OpenIddictEntityFrameworkCoreApplication/Authorization/Token/Scope`（OpenIddict.EntityFrameworkCore 包），无需自定义 |
| 主键 | `AddCore(...).ReplaceDefaultEntities<long>()`（可选；须与 `UseOpenIddict()` 匹配，混用即崩） |
| 流程声明 | 无 `Enable*Flow()`；`Allow*Flow()` + 客户端 GrantTypes 权限共同驱动 |
| ASP.NET Core 扩展命名空间 | `Microsoft.AspNetCore`（非 OpenIddict.Server.AspNetCore） |
| http 豁免 | `UseAspNetCore().DisableTransportSecurityRequirement()`（生产禁止） |

## 实施结果补记（2026-11-29）

- T1-T3：`PyraminxCube.Oidc` 积木 + 宿主交互端点全部落地；集成测试 4/4 + 全量 57/57 绿
- **自给自足闭环实测**：管理端作为 RP 吃自己的 OP——前端登录页"使用 PyraminxCube 账号登录"按钮已点亮
  （K8s 启用 `Authentication__Oidc__*`，OP 种子注册 `pyraminx-admin` 公开客户端）。
  端到端：challenge → OP authorize → 无会话 302 前端登录页 → 密码登录 → `/api/oidc/session` 会话桥 →
  authorize 发码 → RP 回调兑换 → access/refresh/id_token 全套 → userinfo 回显 sub=1 name=admin → refresh 续期 ✓
- 过程中修复：① `IsAuthorizationCodeFlow`（authorize 的 response_type 判断）误用于 token 端点，
  应为 `IsAuthorizationCodeGrantType`（致 ID2024 invalid_grant）；② 服务器漏 `RegisterScopes`（致 invalid_scope）；
  ③ 会话桥 name claim 映射（内部 JWT 的 username claim）
- 未尽事项：生产持久化证书（当前临时密钥，重启令牌失效）；Transport 豁免生产收紧（走 TLS + ForwardedHeaders）；
  consent 同意页（自用跳过）；管理端改走标准 OIDC 客户端（当前内部 JWT 与 OIDC 并存）
