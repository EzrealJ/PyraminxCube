# 2026-05 旧线设计文档归档

> 来源：`backup/may-2026-work` 分支（2026-04-26 ~ 2026-05-10，69 个提交）。
> 该分支是"应用式"开发路线：Vue 前端（rbac-admin）+ 往宿主堆功能 + 纯 SQL 迁移。
> 2026-10-31 主线重构为**积木块包集合**方向后，该路线整体废弃，代码未合并；
> 分支已删除，tag `archive/may-2026-work` 留底（指向 `2b2464b`，可随时考古）。
>
> **使用方式：只参考设计思路与需求清单，不搬代码。** plans 里的实施代码全部贴合旧架构
> （旧路径、旧服务形态），直接复用会与积木块约定冲突。正式立项走
> [workflow/deliverables.md](../../workflow/deliverables.md)。

## 文档清单与现状标注

| 文档 | 主题 | 现状 |
|---|---|---|
| [specs/2026-04-28-menu-management-design.md](specs/2026-04-28-menu-management-design.md) | 菜单管理 + 前端管理后台总设计 | ⭐ **主线缺口**：主线 `FeaturePermission` 已有树形字段（ParentCode/Path/Icon/SortOrder），但无菜单管理特性、无前端后台；本篇"复用 FeaturePermission 做菜单"的思路可直接继承 |
| [specs/2026-04-30-audit-log-viewer-design.md](specs/2026-04-30-audit-log-viewer-design.md) | 审计/操作日志查看页 | ⭐ **主线缺口**：主线 RBAC_Design 仅一句"操作审计"带过，无任何实现设计；筛选 + Before/After 并排 diff 抽屉的交互设计仍适用 |
| [specs/2026-04-29-user-profile-management-design.md](specs/2026-04-29-user-profile-management-design.md) | 个人资料管理（后端 API + 修改密码） | ◐ 主线无此功能；ProfileController 划分与修改密码流程可参考 |
| [specs/2026-04-29-user-profile-frontend-design.md](specs/2026-04-29-user-profile-frontend-design.md) | 个人资料前端页面 | ◐ 同上，依附于尚不存在的前端宿主 |
| [specs/2026-04-29-user-management-design.md](specs/2026-04-29-user-management-design.md) | 用户管理增强（筛选/角色分配/重置密码） | ◐ **大半已被主线覆盖**：主线 `IUserService` 已有 `ResetPasswordAsync` / `AssignRolesAsync` / 分页查询；仅列表筛选与页面交互细节仍有参考价值 |
| [specs/2026-05-04-api-permission-management-design.md](specs/2026-05-04-api-permission-management-design.md) | API 权限管理 | ✅ **已被主线取代**：主线已实现 `IApiPermissionService` + `ApiPermissionsController` + `DataDimensionsController`，架构更完整，本篇仅作历史对照 |
| plans/*.md（6 篇） | 上述各主题的实施计划 | ⚠️ 内含大量旧架构代码与文件路径，**只看拆解思路，不执行** |

## 未归档部分

- 旧线 `docs/CHANGELOG.md`：历史流水，无前瞻价值。
- 旧线 `docs/Database/Migration_Guide.md`：纯 SQL 迁移操作指南，与主线 EF Core + `RbacDataSeeder` 路线相悖；唯一值得留意的经验是 **SQLite 对 `DateTimeOffset` 的兼容坑**（旧线连修 3 个提交才绕过），主线涉及 SQLite 时注意。

## 后续立项提示

主线现成的两个功能缺口，若立项建议按积木块方式重做，参考顺序：

1. **审计日志积木块**（如 `PyraminxCube.AuditLog.*`）：交互设计看 audit-log-viewer spec；
   实体/服务实现思路可考古 tag `archive/may-2026-work` 中 2026-04-29 的审计日志提交串
   （`edfcb99` → `78e0948`：实体、配置、服务、API、用户管理集成）。
2. **菜单管理**：menu-management spec 的实体字段增强方案（Status/Component/IsHidden）
   可与主线现有 `FeaturePermission` 树形字段合并设计。
