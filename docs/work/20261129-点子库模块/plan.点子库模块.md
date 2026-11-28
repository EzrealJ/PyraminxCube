# plan · 点子库模块

> 目标：第二块业务积木 `PyraminxCube.Ideas`——个人点子库（标题/内容/标签/状态流转），
> 验证"新功能域独立成块 + 管理端一行拼上"的积木化核心卖点。复用 RBAC（权限）、Web（统一响应/JWT）、AuditLog（操作留痕）。

## T1 `Ideas.Core`（涉及积木块：Ideas）

纯契约：`IdeaStatus` 常量（0 灵感 / 1 进行中 / 2 已实现 / 3 搁置）、
`IdeaModels`（Create/Update/ListItem/Detail/Query）、`IIdeaService`。

## T2 `Ideas.EntityFrameworkCore`（涉及积木块：Ideas）

`Idea` 实体 + `IdeasDbContext` + `IdeaService`（分页筛选、软删除、多租户）+
`AddIdeasEntityFrameworkCore()`（provider switch 照 RBAC/AuditLog 模式）。

## T3 测试（涉及积木块：Ideas）

SQLite 内存库：CRUD、关键字/标签/状态筛选、软删除不可见、多租户隔离。

## T4 宿主组合（涉及积木块：WebApp、RBAC）

`IdeasController`（list/{id}/create/update/delete，写操作审计埋点）；Program 注册 + EnsureCreated；
appsettings/K8s 清单补 IdeasDb；种子补权限码；K8s env 补 `ConnectionStrings__IdeasDb`。

## T5 前端（涉及积木块：前端）

"点子库"页（/ideas，顶级菜单）：状态/关键字筛选 + 列表 + 编辑抽屉（标题/内容/标签/状态）。

## T6 验证（涉及积木块：全部）

`dotnet test` 全绿 + `pnpm build`；部署冒烟：建/改/搜点子，审计留痕，普通角色默认不可见（未授权）。

## 实施结果补记（2026-11-29）

- T1-T3：Ideas.Core / .EntityFrameworkCore / .Tests 落地并登记 sln；测试 6/6（CRUD/筛选/软删除/租户隔离/分页）
- T4：IdeasController（写操作审计埋点 IDEA/CREATE|UPDATE|DELETE）；宿主注册 + EnsureCreated；K8s env `ConnectionStrings__IdeasDb` 一次配好（吸取 auditlog 教训）；种子补 5 个 `rbac:ideas:*` 权限码
- T5：点子库页（/ideas 顶级菜单，状态/关键字/标签筛选 + 列表 + 编辑抽屉）；`pnpm build` 通过
- T6 验证：全量测试 42/42 两遍全绿；部署冒烟——建点子 → 关键字搜索命中 → 状态流转（灵感→已实现）→ 审计 IDEA/CREATE|UPDATE 留痕 → ops-user 未授权 403；浏览器走查：侧栏"点子库"顶级菜单 + 页面列表渲染，console 零错误
- 过程中修复：IdeasController 初稿审计调用未注入日志服务（提交前发现）；集成测试工厂再次补 IdeasDb 内存库隔离（宿主每加一个独立库都要同步工厂，已记入 T4 经验）
- 未尽事项：Markdown 预览渲染、标签云、IdeaBox 旧点子导入（数据在用户私有仓库，按需再做）
