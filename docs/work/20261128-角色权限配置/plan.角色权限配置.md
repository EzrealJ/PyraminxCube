# plan · 角色权限配置

> 目标：补齐 RBAC 闭环的最后一环——角色授权的前端 UI。后端接口全部现成，零后端改动（种子权限码除外）。

## T1 种子权限码补齐（涉及积木块：RBAC）

`ApiPermissionCatalog` 补 4 条：`rbac:roles:get-api-permissions`、`rbac:roles:get-feature-permissions`、
`rbac:roles:assign-feature-permissions`、`rbac:roles:get-data-scopes`、`rbac:roles:assign-data-scopes`
（assign-api-permissions 已有）。验证：`dotnet test` 全绿。

## T2 前端角色授权页（涉及积木块：前端）

`views/system/role-perms/index.vue`：
- 左侧角色列表（单选），右侧 `a-tabs` 三页
- API 权限：勾选表格（Method/名称/路径），读取 `RoleApiPermissionInfo` 回显，PUT 保存
- 功能权限：`a-tree checkable`（featureApi.tree），GET 回显勾选，PUT 保存
- 数据范围：逐维度 radio（ALL / SELF / 自定义 + scopeIds 多选），GET 回显，PUT `dataScopeConfigs`
- 路由注册 + 菜单数据补一条（/system/role-perms）

## T3 前端 token 自动续期（涉及积木块：前端）

Axios 401 拦截：单飞（single-flight）调用 `/api/auth/refresh` 换新 token 并重放原请求；
续期失败清 storage 踢登录。`/api/auth/refresh` 用裸 axios 调用避免拦截器递归。

## T4 验证（涉及积木块：全部）

`pnpm build` + `dotnet test`；testbed 部署后走查：角色授权页三种授权配置回显与保存、
审计日志出现 ASSIGN_* 记录、手动把 access token 改坏验证静默续期。

## 实施结果补记（2026-11-28）

- T1：种子补 5 个权限码（roles 系列 get/assign 全量），重启幂等生效；后端测试 36/36 绿、`pnpm build` 通过
- T2/T3：角色授权页（左角色列表 + 三 Tab）与 token 单飞续期落地；路由注册，菜单数据补建
- T4 浏览器走查：新菜单出现在侧栏；API 权限 Tab 全量权限码回显勾选（含新种子条目）、"保存"写路径通过（成功消息 + 审计埋点入账）；功能权限 Tab 树渲染正常；数据范围 Tab 空态提示正确（暂无维度）；refresh 链路实测——坏 access_token 返回 401 后 `/api/auth/refresh` 换新成功、重放业务请求返回数据
- 部署踩坑追记：上一轮"重建 PVC"时 hostPath 里的后端产物未同步更新，空库按旧代码建表导致本次新代码查询 `r.Component` 报 `no such column`（tree 接口 500）；二次重建 PVC（此刻产物已最新）修复，菜单数据用脚本重建（1 模块 + 5 页面）
- 未尽事项：数据维度与范围值尚无数据（自用暂不需要，页面已留好入口）；API 权限 Tab 的 apiGroupIds（按组授权）未做 UI；交互级验证同前（浏览器面板未开，指针受限）
