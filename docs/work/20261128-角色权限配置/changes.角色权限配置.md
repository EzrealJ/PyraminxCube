# changes 台账 · 角色权限配置

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 接口(API) | 无 | 角色三种授权全部复用现有端点（GET/PUT `/api/Roles/{id}/api-permissions`、`/feature-permissions`、`/data-scopes`），后端零改动 | WebApp |
| 依赖 | 修改 | RBAC 种子 `ApiPermissionCatalog` 补 4 个既有端点的权限码（roles:get-api-permissions、get/assign-feature-permissions、get/assign-data-scopes），普通角色可被授权使用角色授权页 | RBAC.EntityFrameworkCore |
| 接口(API) | 新增 | 前端新增"角色授权"页（/system/role-perms）：左侧角色列表 + 右侧三 Tab（API 权限勾选表 / 功能权限树勾选 / 数据范围逐维度 ALL/SELF/自定义） | 前端 |
| 行为(逻辑) | 修改 | 前端 Axios 401 拦截升级：先用 refresh_token 调 `/api/auth/refresh` 静默续期并重放原请求，失败才踢回登录页（原为直接踢出） | 前端 |
