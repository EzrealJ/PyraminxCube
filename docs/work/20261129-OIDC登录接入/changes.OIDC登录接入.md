# changes 台账 · OIDC 登录接入

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 数据模型(DB) | 新增 | 新表 `rbac_user_external_identities`（UserId/Provider/Subject/Email/CreateTime，(Provider,Subject) 唯一）；既有表不变，EnsureCreated 直接建新表 | RBAC.EntityFrameworkCore |
| 接口(API) | 新增 | OIDC 依赖方（RP）授权码 + PKCE 流程：`GET /api/auth/oidc/challenge`（302 至 IdP）、`GET /api/auth/oidc/callback`（校验 state/nonce → 验 id_token（JWKS 缓存）→ 身份映射/自动建档 → 签发内部 JWT → 302 回前端）、`GET /api/auth/oidc/status`（前端按钮显隐） | WebApp |
| 配置 | 新增 | `Authentication:Oidc` 配置节（Enabled/Authority/ClientId/ClientSecret/Scopes）；未启用时 OIDC 端点 404，密码登录不受影响 | WebApp |
| 接口(API) | 新增 | 前端：登录页 OIDC 按钮（按 status 显隐）+ `/oidc/callback` 路由接收 token 入库后跳转 | 前端 |
| 行为(逻辑) | 新增 | 身份映射：邮箱匹配已有用户则绑定；否则自动建用户（随机密码，仅外部登录） | RBAC.EntityFrameworkCore |
