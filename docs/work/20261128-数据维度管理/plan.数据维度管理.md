# plan · 数据维度管理

> 目标：补齐数据权限线的管理 UI——维度与范围值的 CRUD 页面，
> 让角色授权页的"数据范围"Tab 有真实可配的维度数据。

## T1 前端页面（涉及积木块：前端）

`views/system/dimensions/index.vue`：
- 左侧维度列表（勾选选中）+ 新增/编辑/删除弹窗
- 右侧所选维度的范围值表格（scopeCode/scopeName）+ 新增/编辑/删除
- API 封装：dimensionApi 补 create/update/remove/scopes CRUD
- 路由注册 + 菜单数据

## T2 种子权限码核对（涉及积木块：RBAC）

检查 `ApiPermissionCatalog` 是否覆盖 data-dimensions 系列端点（list/get-all/create/update/delete/scopes），
缺失则补齐（super_admin 直通不受影响，普通角色授权需要）。

## T3 验证（涉及积木块：全部）

`pnpm build` + `dotnet test`；部署后走查：建维度 → 建范围值 → 角色授权页数据范围 Tab 出现该维度并可保存配置。

## 实施结果补记（2026-11-28）

- T1：数据维度页（左维度列表 + 右范围值管理，全 CRUD）落地，路由与菜单（/system/dimensions）注册
- T2：种子补 12 个 `rbac:data-dimensions:*` 权限码（此前一条都没有，super_admin 直通所以未暴露）
- T3 验证：建"部门"维度 + 研发部/市场部范围值 → 角色授权页数据范围 Tab 给运维角色配"自定义=研发部" → 回读正确；审计 ASSIGN_DATA_SCOPES 留痕
- 过程中发现并适配两个模型细节：① 范围值查询接口是分页结构（data.items），前端三处同步修正，自定义模式改懒加载候选；② `ScopeCode` 模型上是数字编码（`long.Parse`），前端占位提示改为数字示例
- 未尽事项：数据维度页 UI 尚未做浏览器结构走查（与 role-perms 同构，风险低）；`RbacDataScope.ScopeCode` 语义（数字编码）建议在 RBAC 文档基准刷新时写明
