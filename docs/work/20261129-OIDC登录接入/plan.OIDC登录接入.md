# plan · OIDC 登录接入

> 目标：通用 OIDC 依赖方（RP）——配置任意标准 IdP（Authentik/Keycloak/Google/Entra）即可"使用外部账号登录"。
> 授权码 + PKCE；回调后映射/自动创建本地用户并签发内部 JWT，**内部授权体系（角色/API 权限/审计）完全不变**。

## T1 RBAC 外部身份存储（涉及积木块：RBAC）

`RbacUserExternalIdentity` 实体 + DbSet + 唯一索引 (Provider, Subject)；
`IExternalIdentityService`：FindByProviderSubjectAsync / BindAsync / AutoProvisionAsync（邮箱匹配绑定或建用户）。

## T2 OIDC 流程（涉及积木块：WebApp）

- `Authentication:Oidc` Options（Enabled/Authority/ClientId/ClientSecret/Scopes/DisplayName）
- challenge 端点：state/nonce/PKCE verifier 生成（内存缓存 5 分钟，单实例部署）
- callback 端点：token 兑换 → id_token 验签（IdP JWKS，缓存 1 小时；校验 iss/aud/exp/nonce）→ 身份映射 → 内部 JWT 签发 → 302 前端 `/oidc/callback#token`
- status 端点：未启用时 OIDC 端点整体 404

## T3 前端（涉及积木块：前端）

登录页按 status 显隐"使用 {DisplayName} 登录"；`/oidc/callback` 路由解析 token 入 localStorage 后跳转。

## T4 验证（涉及积木块：全部）

`dotnet test` + `pnpm build`；部署冒烟：未启用时端点 404、启用后 challenge 正确 302 至 IdP authorize（可用测试 IdP 或真实 IdP 配置验证）；映射与自动建档逻辑单测覆盖。

## 实施结果补记（2026-11-29）

- T1：外部身份表 + 配置（(Provider,Subject) 唯一索引）+ `IExternalIdentityService`（查询/绑定/自动建档）落地，已注册 DI；自动建档含随机密码（密码通道不可用）与 Profile 初始化
- T2：授权码 + PKCE 全流程实现——discovery 缓存、state/nonce/verifier 内存暂存（5 分钟过期）、id_token 验签（JWKS 缓存 1h，iss/aud/exp/nonce 校验）、身份映射后签发内部 JWT、fragment 回传前端；`Enabled=false` 时三个端点 404
- T3：登录页 OIDC 按钮（按 status 显隐）+ `/oidc/callback` 路由（fragment 解析入库，`history.replaceState` 清痕迹）
- T4 验证：全量测试 53/53 绿、`pnpm build` 通过；部署冒烟——未启用时 status/challenge 均 404、密码登录无回归；**真实 IdP 全流程未跑**（需提供 IdP），映射与自动建档的单测补齐列入未尽事项

## IdP 接入指引（启用步骤）

1. IdP 侧建客户端：回调地址填 `http://192.168.28.50:30522/api/auth/oidc/callback`（confidential client，取 ClientId/Secret）
2. K8s 部署补环境变量（`kubectl edit deploy pyraminx-webapp` 或改清单）：
   - `Authentication__Oidc__Enabled=true`
   - `Authentication__Oidc__Authority=https://<idp域名>/（realm 路径）`
   - `Authentication__Oidc__ClientId` / `ClientSecret`
   - `Authentication__Oidc__RedirectUri=http://192.168.28.50:30522/api/auth/oidc/callback`
   - `Authentication__Oidc__FrontendCallbackUrl=http://192.168.28.50:30580/oidc/callback`
   - `Authentication__Oidc__DisplayName`（按钮文案，如"Authentik"）
3. 重启 Deployment；登录页出现"使用 XX 登录"，点击走完整流程
4. 注意：若前端与管理端不同源，确认 IdP 的 CORS 允许来自前端域的授权请求

## 未尽事项

- 真实 IdP 端到端验证（待用户提供 IdP 或在 testbed 搭 Authentik）
- `ExternalIdentityService` 的映射/自动建档单测
- Passkey/WebAuthn（下一步候选）；登录失败限流
