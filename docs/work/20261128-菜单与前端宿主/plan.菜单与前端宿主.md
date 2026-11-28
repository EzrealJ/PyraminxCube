# plan · 菜单与前端宿主

> 说明：主线 `FeaturePermissionsController` 已具备完整的树形 CRUD / 排序 / 关联 API 能力（菜单管理后端 90% 现成），
> 本任务补齐菜单字段与前端宿主。交互设计参考 docs/archive/2026-05-legacy-designs 的 menu-management / audit-log-viewer spec。

## T1 RBAC 菜单字段（涉及积木块：RBAC）

- 实体 `RbacFeaturePermission` + 配置：Status / Component / IsHidden
- DTO 全链（Info / CreateRequest / UpdateRequest / 树节点）与 `FeaturePermissionService` 同步
- `GetEnabledTreeAsync`（用户菜单树）过滤 Status=1 且 IsHidden=false
- 种子不动：菜单数据由前端管理页建立

验证：`dotnet build` + 全量 `dotnet test`。

## T2 前端宿主骨架（涉及积木块：前端）

`src/frontend/rbac-admin/`：Vite + Vue 3 + TS + Ant Design Vue + Pinia + Vue Router + Axios；
API 层（统一响应解包、401 跳登录、token 注入）+ 登录页 + 主布局（侧栏动态菜单 + 顶栏）+ 路由守卫。

## T3 业务页面（涉及积木块：前端）

- 功能权限（菜单）管理：树形表格 + CRUD + 排序 + 隐藏/禁用
- 用户管理：列表筛选 + 创建 / 编辑 / 重置密码 / 分配角色
- 角色管理：列表 + CRUD
- 审计日志：列表筛选 + 详情抽屉（before/after JSON）

验证：`pnpm build` 通过。

## T4 部署与冒烟（涉及积木块：全部）

- 本地 build 产物 → testbed hostPath → K8s nginx（含 /api 反代）+ NodePort 30580
- 冒烟：登录 → 建菜单 → 菜单出现于侧栏 → 用户/角色管理页可用 → 操作后审计日志页可见

## 实施结果补记（2026-11-28）

- T1：实体/TreeNode/Create/Update 契约补 `Component` / `IsHidden`（`Status` 主线已有，服务里留了待接的注释）；`GetEnabledTreeAsync` 重构为 `LoadTreeAsync(enabledOnly)`，按 Status=1 且非隐藏过滤；Create/Update 全链映射补齐。全量测试 36/36 绿
- T2/T3：`src/frontend/rbac-admin/` 手工搭建 Vite + Vue3 + TS + Ant Design Vue + Pinia 工程（17 个源文件）：Axios 统一响应解包 + 401 处理、登录页、动态菜单布局（`tree/enabled` 渲染侧栏 + SPA 路由守卫）、菜单管理（树形表格 + 弹窗 CRUD + 隐藏/禁用开关）、用户管理（筛选/创建/编辑/启停/重置密码/分配角色）、角色管理、操作日志（筛选 + 详情抽屉 before/after JSON）；`pnpm build` 通过
- T4：testbed 部署 nginx:alpine（hostPath + ConfigMap 反代 `/api` → pyraminx-webapp Service）+ NodePort 30580；重建后端 PVC（新列需重建表，EnsureCreated 不 ALTER 旧表）
- 冒烟：前端域名登录 → 建系统模块 + 4 页面菜单 → `tree/enabled` 返回正确树 → 创建用户触发 USER/CREATE 审计——全链路通
- 实施中修的问题：vite 缺 `@` alias、tsconfig.node 缺 @types/node、部署清单本地/服务器漂移导致镜像回退 8.0（已改回）、PVC 误删后未重建引发 Pending（已重建）
- 未尽事项：菜单数据靠管理页手工建立（无种子）；前端 chunk 较大（AntD 全量引入，可后续按需加载）；菜单与 API 权限的关联分配页未做（后端接口已有）
- 追记（同日）：补做浏览器 UI 走查（内置浏览器无障碍结构 + 控制台/网络检查）——登录守卫重定向、动态菜单渲染（数据库配置的 5 项全部出现在侧栏）、菜单管理树形表格、用户/角色/审计日志四页数据加载全部通过，console 零错误、API 全 200。
  发现并修复两个问题：① 角色管理页误加了后端不存在的 `status` 列（`RoleListItem` 无该字段，`undefined === 1` 恒假导致全部显示"禁用"），已删除该列；② nginx 的 index.html 未禁缓存，发版后浏览器会读到旧入口，已加 `Cache-Control: no-cache`（assets 仍长缓存）。
  交互级验证（表单输入、弹窗提交）因内置浏览器面板未打开受限，仅覆盖到结构渲染与数据链路；需要可视化回归时可打开 Qoder 内置 Browser 面板后补截图走查
