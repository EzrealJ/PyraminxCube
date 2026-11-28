# changes 台账 · 点子库模块

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 依赖 | 新增 | 新增积木块 `PyraminxCube.Ideas.Core` / `.EntityFrameworkCore` 及测试项目，登记 `PyraminxCube.sln` | Ideas |
| 数据模型(DB) | 新增 | 独立 `IdeasDbContext` 与 `ideas` 表（标题/内容/标签/状态/软删除/多租户），`AddIdeasEntityFrameworkCore()`（配置节 `Ideas:DbType` / `Ideas:ConnectionString`） | Ideas |
| 接口(API) | 新增 | `IIdeaService`：Create / Update / Delete / GetById / GetPagedList（关键字 + 标签 + 状态筛选）；宿主 `/api/Ideas` RESTful 端点，写操作带审计埋点 | Ideas、WebApp |
| 配置 | 新增 | 种子补 5 个 `rbac:ideas:*` 权限码；K8s 部署补 `ConnectionStrings__IdeasDb`（/data/ideas.db） | RBAC.EntityFrameworkCore、部署 |
| 接口(API) | 新增 | 管理端新增"点子库"页（/ideas）：状态/关键字筛选 + 列表 + 编辑抽屉 | 前端 |
