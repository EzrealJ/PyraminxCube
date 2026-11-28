# changes 台账 · 菜单与前端宿主

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 数据模型(DB) | 修改 | `rbac_feature_permissions` 表新增字段：`Status`（0 禁用/1 启用，默认 1）、`Component`（前端组件路径）、`IsHidden`（有权限但不显示，默认 false）；既有数据取默认值 | RBAC.EntityFrameworkCore |
| 接口(API) | 修改 | 功能权限全链 DTO（Info / Create / Update / 树节点）携带新字段；`tree/enabled`（用户菜单树）按 Status 与 IsHidden 过滤 | RBAC |
| 依赖 | 新增 | 新建前端宿主 `src/frontend/rbac-admin`（Vite + Vue 3 + TypeScript + Ant Design Vue + Pinia + Vue Router + Axios） | 前端 |
| 接口(API) | 新增 | 前端管理端：JWT 登录、动态菜单布局、功能权限（菜单）管理、用户管理、角色管理、审计日志查看六个模块 | 前端 |
| 配置 | 新增 | testbed 新增前端部署：nginx 静态托管 + `/api` 反代至 pyraminx-webapp Service，NodePort 30580 | 部署 |
