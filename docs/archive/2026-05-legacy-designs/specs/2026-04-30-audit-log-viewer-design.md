# 审计日志查看页面设计

## 概述

在 Vue 前端添加审计日志（操作日志）查看页面，支持按模块、操作类型、时间范围筛选，并提供详情查看功能，展示数据变更对比。

## 需求

### 功能需求

1. 日志列表展示（分页）
2. 筛选功能：模块、操作类型、时间范围
3. 详情查看：右侧抽屉展示
4. 变更对比：BeforeData 与 AfterData 并排展示

### 非功能需求

- JSON 字段按字母排序，确保对比一致性
- 遵循现有前端代码风格和模式

## 技术方案

### 后端调整

#### 1. JSON 序列化配置

修改 `OperationLogService.cs`，在保存日志时使用有序序列化：

```csharp
private static readonly JsonSerializerOptions _jsonOptions = new()
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
};

// 使用 System.Text.Json 的默认行为已是按声明顺序
// 如需字母排序，可自定义 JsonConverter 或使用 Dictionary 排序
```

**决策**：使用 `System.Text.Json` 默认行为（按声明顺序），前端使用格式化展示即可。如需严格字母排序，可在后续优化中添加。

### 前端实现

#### 1. API 客户端

文件：`src/frontend/rbac-admin/src/api/operationLog.ts`

```typescript
// 类型定义
interface OperationLogListItem { ... }
interface OperationLogDetail { ... }
interface OperationLogQueryParams { ... }

// API 方法
operationLogApi.getList(params)
operationLogApi.getCount(params)
operationLogApi.getDetail(id)
```

#### 2. 路由配置

修改：`src/frontend/rbac-admin/src/router/routes.ts`

```typescript
{
  path: 'operation-log',
  name: 'OperationLogManagement',
  component: () => import('@/views/system/operation-log/index.vue'),
  meta: { title: '操作日志', icon: 'file-text' }
}
```

#### 3. 页面组件

文件：`src/views/system/operation-log/index.vue`

**筛选区：**
- 模块下拉框：USER, ROLE, PERMISSION, MENU 等
- 操作类型下拉框：CREATE, UPDATE, DELETE, LOGIN 等
- 时间范围选择器：DateTimeRangePicker

**表格列：**

| 列名 | 字段 | 宽度 | 说明 |
|------|------|------|------|
| 操作用户 | Username | 120px | |
| 模块 | Module | 120px | Tag 展示 |
| 操作类型 | Action | 100px | Tag 展示，不同类型不同颜色 |
| 目标类型 | TargetType | 100px | |
| 目标名称 | TargetName | 150px | 可空 |
| IP 地址 | IpAddress | 130px | |
| 操作时间 | CreateTime | 180px | 格式化显示 |

**详情抽屉：**

- 宽度：60% 或 800px
- 内容分两区：
  1. 基本信息：垂直表单布局展示所有字段
  2. 数据变更：左右两列并排展示 BeforeData 和 AfterData

**JSON 展示：**
- 使用 `<pre>` 标签 + 代码样式
- 或使用 `vue-json-pretty` 库（可选，后续优化）

## 文件清单

### 新增文件

| 文件路径 | 说明 |
|----------|------|
| `src/frontend/rbac-admin/src/api/operationLog.ts` | API 客户端 |
| `src/frontend/rbac-admin/src/views/system/operation-log/index.vue` | 日志页面组件 |

### 修改文件

| 文件路径 | 说明 |
|----------|------|
| `src/frontend/rbac-admin/src/router/routes.ts` | 添加路由 |

## 界面交互

### 列表页流程

1. 页面加载时自动获取第一页数据
2. 筛选条件变更后重置到第一页
3. 分页变更时重新获取数据

### 详情查看流程

1. 点击表格行，打开右侧抽屉
2. 抽屉内展示基本信息和数据变更
3. BeforeData/AfterData 使用格式化 JSON 展示

## 测试要点

1. 筛选功能：各筛选项独立和组合使用
2. 分页功能：翻页、切换每页条数
3. 详情展示：有/无 BeforeData/AfterData 的情况
4. 空数据处理：列表为空时的提示

## 后续优化

1. JSON 差异高亮（使用 diff 库）
2. 导出功能
3. 用户下拉搜索（如需要）
