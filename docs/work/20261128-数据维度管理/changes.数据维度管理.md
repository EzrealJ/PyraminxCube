# changes 台账 · 数据维度管理

| 类型 | 动词 | 变更内容 | 涉及积木块 |
|---|---|---|---|
| 接口(API) | 无 | 维度与范围值管理复用现有 `/api/DataDimensions` 全套端点，后端零改动 | WebApp |
| 接口(API) | 新增 | 前端新增"数据维度"页（/system/dimensions）：左侧维度列表（CRUD）+ 右侧范围值管理（CRUD），供角色授权页数据范围 Tab 使用 | 前端 |
| 配置 | 新增 | 菜单数据补一条"数据维度"页面（/system/dimensions）；种子补对应 API 权限码 `rbac:data-dimensions:*`（如目录缺失） | RBAC.EntityFrameworkCore、前端 |
