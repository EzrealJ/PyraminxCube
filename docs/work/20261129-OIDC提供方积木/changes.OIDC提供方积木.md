# changes 台账 · OIDC 提供方积木

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 依赖 | 新增 | 新增积木块 `PyraminxCube.Oidc`（基于 OpenIddict 的 OIDC 提供方）及测试项目，登记 `PyraminxCube.sln`；NuGet 引入 OpenIddict.AspNetCore / OpenIddict.EntityFrameworkCore（CPM） | Oidc |
| 数据模型(DB) | 新增 | 独立 `OidcDbContext`：OpenIddict 应用/授权/令牌三张表（客户端注册与发放记录） | Oidc |
| 接口(API) | 新增 | 标准 OIDC 端点：`/connect/authorize`（授权码+PKCE，未登录 302 前端登录页）、`/connect/token`（code/refresh/client_credentials）、`/connect/userinfo`；`/api/oidc/session`（内部 JWT 换 OP 签名会话 cookie，SPA 联合桥） | Oidc |
| 接口(API) | 新增 | 客户端注册：种子 demo 客户端（机密：client_credentials；公开 SPA：授权码+PKCE）；客户端 CRUD 管理留后续 | Oidc |
| 配置 | 新增 | 开发期加密/签名证书（AddDevelopment*Certificate），生产换正式证书；`Oidc` 配置节（Issuer 等） | Oidc |
