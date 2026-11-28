# API 权限管理功能设计

> 日期：2026-05-04

## 1. 功能概述

API 权限管理用于管理系统中所有 API 接口的注册、分组和授权。管理员可以通过后台管理界面对 API 进行增删改查、按分组管理，并支持自动扫描代码中的 API 进行批量导入。

## 2. 功能清单

| 功能编号 | 功能名称 | 功能描述 | 优先级 |
|---------|---------|---------|-------|
| A-001 | API分组列表 | 分页查询API分组 | P0 |
| A-002 | 新增API分组 | 创建新的API分组 | P0 |
| A-003 | 编辑API分组 | 修改分组信息 | P0 |
| A-004 | 删除API分组 | 删除分组（检查是否有关联的API） | P0 |
| A-005 | API列表 | 查看所有已注册的API | P0 |
| A-006 | 新增API | 手动注册新的API | P0 |
| A-007 | 编辑API | 修改API信息 | P0 |
| A-008 | 删除API | 删除API记录 | P0 |
| A-009 | 绑定到分组 | 将API分配到分组 | P0 |
| A-010 | 自动扫描API | 从代码注解自动发现并注册API | P1 |
| A-011 | 批量导入API | 将扫描发现的API批量导入到数据库 | P1 |

## 3. 后端 API 设计

### 3.1 API 分组管理

| 方法 | 路径 | 说明 |
|------|------|------|
| GET | /api/rbac/api-groups | 分页查询分组（支持按名称筛选） |
| POST | /api/rbac/api-groups | 新增分组 |
| PUT | /api/rbac/api-groups/{id} | 编辑分组 |
| DELETE | /api/rbac/api-groups/{id} | 删除分组 |
| GET | /api/rbac/api-groups/{id}/apis | 获取分组下的所有API |

### 3.2 API 权限管理

| 方法 | 路径 | 说明 |
|------|------|------|
| GET | /api/rbac/api-permissions | 分页查询API（支持按名称/路径/方法/分组筛选） |
| POST | /api/rbac/api-permissions | 新增API |
| PUT | /api/rbac/api-permissions/{id} | 编辑API |
| DELETE | /api/rbac/api-permissions/{id} | 删除API |
| POST | /api/rbac/api-permissions/bind-group | 绑定API到分组 |
| POST | /api/rbac/api-permissions/unbind-group | 从分组解绑API |

### 3.3 自动扫描

| 方法 | 路径 | 说明 |
|------|------|------|
| POST | /api/rbac/api-permissions/scan | 扫描并返回所有待注册的API |
| POST | /api/rbac/api-permissions/import | 批量导入API |

## 4. 数据模型

### 4.1 API分组 (RbacApiGroup)

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| Id | long | 是 | 主键 |
| GroupCode | string | 是 | 分组编码，唯一，如 USER_MANAGEMENT |
| GroupName | string | 是 | 分组名称，如 用户管理 |
| Description | string | 否 | 分组描述 |
| SortOrder | int | 否 | 排序号 |
| IsValid | bool | 是 | 软删除标记 |
| CreateUserId | long | 是 | 创建人ID |
| CreateTime | DateTime | 是 | 创建时间 |
| ModifyUserId | long | 否 | 最后修改人ID |
| ModifyTime | DateTime | 否 | 最后修改时间 |

### 4.2 API权限 (RbacApiPermission)

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| Id | long | 是 | 主键 |
| ApiCode | string | 是 | API编码，唯一，如 user:list |
| ApiName | string | 是 | API名称，如 获取用户列表 |
| Endpoint | string | 是 | 接口路径，如 /api/users |
| HttpMethod | string | 是 | HTTP方法：GET/POST/PUT/DELETE |
| Description | string | 否 | 接口描述 |
| RequireAuth | bool | 否 | 是否需要登录，默认true |
| RequirePermission | bool | 否 | 是否需要授权，默认true |
| IsValid | bool | 是 | 软删除标记 |
| CreateUserId | long | 是 | 创建人ID |
| CreateTime | DateTime | 是 | 创建时间 |
| ModifyUserId | long | 否 | 最后修改人ID |
| ModifyTime | DateTime | 否 | 最后修改时间 |

### 4.3 API与分组关联 (RbacApiGroupMapping)

| 字段 | 类型 | 必填 | 说明 |
|------|------|------|------|
| Id | long | 是 | 主键 |
| ApiGroupId | long | 是 | API分组ID |
| ApiPermissionId | long | 是 | API权限ID |
| IsValid | bool | 是 | 软删除标记 |

## 5. 前端页面设计

### 5.1 融合要求

前端需与现有项目风格保持一致：
1. **组件风格**：使用 Ant Design Vue 组件库
2. **布局风格**：与 `data-dimension` 页面保持一致（Tab 切换、表格、弹窗）
3. **目录结构**：新建 `src/views/system/api-permission/` 目录
4. **API调用**：使用现有的 API 封装模式
5. **响应式**：适配不同屏幕尺寸

### 5.2 界面布局

采用 **三 Tab 切换** 布局，与现有数据权限管理风格一致：

```
┌─────────────────────────────────────────────────────────────┐
│  API权限管理                                    [+ 新增API] │
├─────────────────────────────────────────────────────────────┤
│  [API分组]  [API管理]  [自动扫描]                            │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  （Tab 内容区域）                                           │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

### 5.2 Tab 1: API分组管理

**分组列表：**
- 表格展示：分组编码、分组名称、描述、排序号、API数量、操作
- 操作列：编辑、查看API、删除
- 顶部按钮：新增分组

**新增/编辑分组弹窗：**
- 分组编码（新增时必填，编辑时不可修改）
- 分组名称（必填）
- 描述（选填）
- 排序号（选填）

### 5.3 Tab 2: API管理

**API列表：**
- 筛选条件：API名称/编码、接口路径、HTTP方法、所属分组
- 表格展示：API编码、API名称、接口路径、HTTP方法、所属分组、描述、操作
- 操作列：编辑、分配到分组、删除
- 顶部按钮：新增API

**新增/编辑API弹窗：**
- API编码（必填，唯一）
- API名称（必填）
- 接口路径（必填）
- HTTP方法（必填，下拉选择）
- 描述（选填）
- 需要登录（开关）
- 需要授权（开关）

**分配到分组：**
- 穿梭框（Transfer）组件
- 左侧：可选分组
- 右侧：已选分组

### 5.4 Tab 3: 自动扫描

**扫描流程：**
1. 点击「开始扫描」按钮
2. 后端扫描所有 Controller 的 Action 方法，查找带有 `[ApiPermission]` 标记或 HTTP 方法标记的接口
3. 返回扫描结果：已存在（显示状态）、新增（可导入）

**扫描结果列表：**
| 字段 | 说明 |
|------|------|
| 复选框 | 可勾选要导入的API |
| 接口路径 | API端点 |
| HTTP方法 | GET/POST/PUT/DELETE |
| 状态 | 已存在/新增 |
| 已存在信息 | 如果已存在，显示原有信息 |

**底部按钮：**
- 导入选中
- 全部导入

## 6. 自动扫描实���

### 6.1 扫描逻辑

1. **获取已注册的API**：从数据库查询所有 `RbacApiPermission`，记录 `(Endpoint, HttpMethod)` 组合
2. **扫描Controller**：通过反射扫描程序集中所有继承 `ControllerBase` 的类
3. **提取API信息**：
   - 从 Action 方法获取路由信息
   - 从 HTTP 方法属性获取方法类型
   - 从 `[ApiPermission]` 特性获取 API 编码和名称
4. **对比结果**：对比扫描结果与已注册API，返回差异

### 6.2 扫描结果格式

```json
{
  "total": 25,
  "newCount": 8,
  "existsCount": 17,
  "items": [
    {
      "endpoint": "/api/users",
      "httpMethod": "GET",
      "apiCode": "user:list",
      "apiName": "获取用户列表",
      "status": "exists",
      "existsId": 1
    },
    {
      "endpoint": "/api/users",
      "httpMethod": "POST",
      "apiCode": "user:create",
      "apiName": "创建用户",
      "status": "new"
    }
  ]
}
```

## 7. 业务规则

1. **分组编码唯一**：同一系统内，分组编码不能重复
2. **API编码唯一**：同一系统内，API编码不能重复
3. **端点+方法唯一**：同一系统内，同一端点+HTTP方法组合只能有一条记录
4. **删除分组检查**：删除分组前检查是否有API关联，如有则提示先解绑
5. **删除API检查**：删除API前检查是否有角色关联，如有则提示先解除授权

## 8. 依赖关系

- 后端服务层：需要 `IApiGroupService`、`IApiPermissionService`
- 数据访问层：使用现有的 `RbacDbContext` 和实体
- 前端组件：使用 Ant Design Vue 组件库

## 9. 优先级建议

**第一阶段（P0）：**
- API分组管理（增删改查）
- API权限管理（增删改查）
- API绑定到分组

**第二阶段（P1）：**
- 自动扫描API
- 批量导入API