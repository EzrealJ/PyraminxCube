# 审计日志查看页面实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在 Vue 前端添加审计日志查看页面，支持筛选、分页和详情查看

**Architecture:** 前端使用 Vue 3 + TypeScript + Ant Design Vue，通过 API 客户端调用已有后端接口，页面包含筛选区、表格和详情抽屉

**Tech Stack:** Vue 3, TypeScript, Ant Design Vue, Axios

---

## 文件结构

### 新增文件

| 文件路径 | 职责 |
|----------|------|
| `src/frontend/rbac-admin/src/api/operationLog.ts` | API 客户端，包含类型定义和请求方法 |
| `src/frontend/rbac-admin/src/views/system/operation-log/index.vue` | 日志页面组件，筛选、表格、抽屉 |

### 修改文件

| 文件路径 | 职责 |
|----------|------|
| `src/frontend/rbac-admin/src/router/routes.ts` | 添加操作日志路由 |

---

## Task 1: 创建 API 客户端

**Files:**
- Create: `src/frontend/rbac-admin/src/api/operationLog.ts`

- [ ] **Step 1: 创建 operationLog.ts API 客户端文件**

```typescript
import request from './request'
import type { ApiResponse } from '@/types/api'

// 操作日志列表项
export interface OperationLogListItem {
  id: number
  userId: number
  username: string
  module: string
  action: string
  targetType: string
  targetId: number
  targetName?: string
  ipAddress?: string
  createTime: string
}

// 操作日志详情
export interface OperationLogDetail extends OperationLogListItem {
  beforeData?: string
  afterData?: string
  userAgent?: string
}

// 查询参数
export interface OperationLogQueryParams {
  module?: string
  action?: string
  userId?: number
  targetId?: number
  startTime?: string
  endTime?: string
  pageIndex: number
  pageSize: number
}

export const operationLogApi = {
  // 获取日志列表
  getList(params: OperationLogQueryParams): Promise<ApiResponse<OperationLogListItem[]>> {
    return request.get('/OperationLogs', { params })
  },

  // 获取日志总数
  getCount(params: Omit<OperationLogQueryParams, 'pageIndex' | 'pageSize'>): Promise<ApiResponse<{ count: number }>> {
    return request.get('/OperationLogs/count', { params })
  },

  // 获取日志详情
  getDetail(id: number): Promise<ApiResponse<OperationLogDetail>> {
    return request.get(`/OperationLogs/${id}`)
  }
}
```

- [ ] **Step 2: 验证文件创建成功**

Run: `ls -la src/frontend/rbac-admin/src/api/operationLog.ts`
Expected: 文件存在

- [ ] **Step 3: 提交代码**

```bash
git add src/frontend/rbac-admin/src/api/operationLog.ts
git commit -m "feat(api): add operation log API client"
```

---

## Task 2: 添加路由配置

**Files:**
- Modify: `src/frontend/rbac-admin/src/router/routes.ts`

- [ ] **Step 1: 在 routes.ts 的 system 子路由中添加操作日志路由**

在 `src/frontend/rbac-admin/src/router/routes.ts` 文件中，找到 `/system` 路由的 children 数组，在 `role` 路由之后添加：

```typescript
      {
        path: 'operation-log',
        name: 'OperationLogManagement',
        component: () => import('@/views/system/operation-log/index.vue'),
        meta: { title: '操作日志', icon: 'file-text' }
      }
```

完整上下文（修改后的 children 数组部分）：

```typescript
    children: [
      {
        path: 'menu',
        name: 'MenuManagement',
        component: () => import('@/views/system/menu/index.vue'),
        meta: { title: '菜单管理', icon: 'menu' }
      },
      {
        path: 'user',
        name: 'UserManagement',
        component: () => import('@/views/system/user/index.vue'),
        meta: { title: '用户管理', icon: 'user' }
      },
      {
        path: 'role',
        name: 'RoleManagement',
        component: () => import('@/views/system/role/index.vue'),
        meta: { title: '角色管理', icon: 'team' }
      },
      {
        path: 'operation-log',
        name: 'OperationLogManagement',
        component: () => import('@/views/system/operation-log/index.vue'),
        meta: { title: '操作日志', icon: 'file-text' }
      }
    ]
```

- [ ] **Step 2: 提交代码**

```bash
git add src/frontend/rbac-admin/src/router/routes.ts
git commit -m "feat(router): add operation log route"
```

---

## Task 3: 创建操作日志页面组件

**Files:**
- Create: `src/frontend/rbac-admin/src/views/system/operation-log/index.vue`

- [ ] **Step 1: 创建 operation-log 目录**

```bash
mkdir -p src/frontend/rbac-admin/src/views/system/operation-log
```

- [ ] **Step 2: 创建页面组件文件**

```vue
<template>
  <div class="operation-log-management">
    <a-card title="操作日志" :bordered="false">
      <!-- 筛选区域 -->
      <a-form layout="inline" :model="queryParams" class="mb-4">
        <a-form-item label="模块">
          <a-select
            v-model:value="queryParams.module"
            placeholder="请选择模块"
            allow-clear
            style="width: 140px"
          >
            <a-select-option value="USER">用户</a-select-option>
            <a-select-option value="ROLE">角色</a-select-option>
            <a-select-option value="PERMISSION">权限</a-select-option>
            <a-select-option value="MENU">菜单</a-select-option>
            <a-select-option value="AUTH">认证</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="操作类型">
          <a-select
            v-model:value="queryParams.action"
            placeholder="请选择操作类型"
            allow-clear
            style="width: 120px"
          >
            <a-select-option value="CREATE">创建</a-select-option>
            <a-select-option value="UPDATE">更新</a-select-option>
            <a-select-option value="DELETE">删除</a-select-option>
            <a-select-option value="LOGIN">登录</a-select-option>
            <a-select-option value="LOGOUT">登出</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="操作时间">
          <a-range-picker
            v-model:value="dateRange"
            :show-time="{ format: 'HH:mm:ss' }"
            format="YYYY-MM-DD HH:mm:ss"
            @change="handleDateRangeChange"
          />
        </a-form-item>
        <a-form-item>
          <a-space>
            <a-button type="primary" @click="handleSearch">查询</a-button>
            <a-button @click="handleReset">重置</a-button>
          </a-space>
        </a-form-item>
      </a-form>

      <a-table
        :columns="columns"
        :data-source="tableData"
        :loading="loading"
        :pagination="pagination"
        row-key="id"
        @change="handleTableChange"
        @row="handleRowClick"
      >
        <template #bodyCell="{ column, record }">
          <template v-if="column.key === 'module'">
            <a-tag :color="getModuleColor(record.module)">{{ getModuleLabel(record.module) }}</a-tag>
          </template>
          <template v-else-if="column.key === 'action'">
            <a-tag :color="getActionColor(record.action)">{{ getActionLabel(record.action) }}</a-tag>
          </template>
          <template v-else-if="column.key === 'createTime'">
            {{ formatTime(record.createTime) }}
          </template>
        </template>
      </a-table>
    </a-card>

    <!-- 详情抽屉 -->
    <a-drawer
      v-model:open="drawerVisible"
      title="操作日志详情"
      :width="800"
      :destroy-on-close="true"
    >
      <template v-if="logDetail">
        <a-descriptions :column="2" bordered>
          <a-descriptions-item label="操作用户">{{ logDetail.username }}</a-descriptions-item>
          <a-descriptions-item label="IP 地址">{{ logDetail.ipAddress || '-' }}</a-descriptions-item>
          <a-descriptions-item label="模块">{{ getModuleLabel(logDetail.module) }}</a-descriptions-item>
          <a-descriptions-item label="操作类型">{{ getActionLabel(logDetail.action) }}</a-descriptions-item>
          <a-descriptions-item label="目标类型">{{ logDetail.targetType }}</a-descriptions-item>
          <a-descriptions-item label="目标名称">{{ logDetail.targetName || '-' }}</a-descriptions-item>
          <a-descriptions-item label="操作时间" :span="2">{{ formatTime(logDetail.createTime) }}</a-descriptions-item>
          <a-descriptions-item label="User Agent" :span="2">{{ logDetail.userAgent || '-' }}</a-descriptions-item>
        </a-descriptions>

        <!-- 数据变更对比 -->
        <template v-if="logDetail.beforeData || logDetail.afterData">
          <a-divider>数据变更</a-divider>
          <a-row :gutter="16">
            <a-col :span="12">
              <a-card title="修改前" size="small">
                <pre class="json-content">{{ formatJson(logDetail.beforeData) }}</pre>
              </a-card>
            </a-col>
            <a-col :span="12">
              <a-card title="修改后" size="small">
                <pre class="json-content">{{ formatJson(logDetail.afterData) }}</pre>
              </a-card>
            </a-col>
          </a-row>
        </template>
      </template>
    </a-drawer>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import type { TableColumnType, TableProps } from 'ant-design-vue'
import type { Dayjs } from 'dayjs'
import dayjs from 'dayjs'
import {
  operationLogApi,
  type OperationLogListItem,
  type OperationLogDetail,
  type OperationLogQueryParams
} from '@/api/operationLog'

const loading = ref(false)
const tableData = ref<OperationLogListItem[]>([])
const drawerVisible = ref(false)
const logDetail = ref<OperationLogDetail | null>(null)

// 筛选相关
const dateRange = ref<[Dayjs, Dayjs]>()
const queryParams = reactive<OperationLogQueryParams>({
  module: undefined,
  action: undefined,
  startTime: undefined,
  endTime: undefined,
  pageIndex: 1,
  pageSize: 10
})

const pagination = reactive({
  current: 1,
  pageSize: 10,
  total: 0,
  showSizeChanger: true,
  showTotal: (t: number) => `共 ${t} 条`
})

const columns: TableColumnType[] = [
  { title: '操作用户', dataIndex: 'username', key: 'username', width: 120 },
  { title: '模块', dataIndex: 'module', key: 'module', width: 100 },
  { title: '操作类型', dataIndex: 'action', key: 'action', width: 100 },
  { title: '目标类型', dataIndex: 'targetType', key: 'targetType', width: 100 },
  { title: '目标名称', dataIndex: 'targetName', key: 'targetName', width: 150 },
  { title: 'IP 地址', dataIndex: 'ipAddress', key: 'ipAddress', width: 130 },
  { title: '操作时间', dataIndex: 'createTime', key: 'createTime', width: 180 }
]

// 模块映射
const moduleMap: Record<string, { label: string; color: string }> = {
  USER: { label: '用户', color: 'blue' },
  ROLE: { label: '角色', color: 'green' },
  PERMISSION: { label: '权限', color: 'orange' },
  MENU: { label: '菜单', color: 'purple' },
  AUTH: { label: '认证', color: 'cyan' }
}

// 操作类型映射
const actionMap: Record<string, { label: string; color: string }> = {
  CREATE: { label: '创建', color: 'green' },
  UPDATE: { label: '更新', color: 'blue' },
  DELETE: { label: '删除', color: 'red' },
  LOGIN: { label: '登录', color: 'cyan' },
  LOGOUT: { label: '登出', color: 'orange' }
}

function getModuleLabel(module: string): string {
  return moduleMap[module]?.label || module
}

function getModuleColor(module: string): string {
  return moduleMap[module]?.color || 'default'
}

function getActionLabel(action: string): string {
  return actionMap[action]?.label || action
}

function getActionColor(action: string): string {
  return actionMap[action]?.color || 'default'
}

function formatTime(time: string): string {
  return dayjs(time).format('YYYY-MM-DD HH:mm:ss')
}

function formatJson(json?: string): string {
  if (!json) return '-'
  try {
    const obj = JSON.parse(json)
    return JSON.stringify(obj, null, 2)
  } catch {
    return json
  }
}

async function fetchData() {
  loading.value = true
  try {
    const params: OperationLogQueryParams = {
      ...queryParams,
      pageIndex: pagination.current,
      pageSize: pagination.pageSize
    }
    const [listRes, countRes] = await Promise.all([
      operationLogApi.getList(params),
      operationLogApi.getCount(params)
    ])
    if (listRes.success && listRes.data) {
      tableData.value = listRes.data
    }
    if (countRes.success && countRes.data) {
      pagination.total = countRes.data.count
    }
  } finally {
    loading.value = false
  }
}

function handleDateRangeChange(dates: [Dayjs, Dayjs] | null) {
  if (dates) {
    queryParams.startTime = dates[0].format('YYYY-MM-DDTHH:mm:ssZ')
    queryParams.endTime = dates[1].format('YYYY-MM-DDTHH:mm:ssZ')
  } else {
    queryParams.startTime = undefined
    queryParams.endTime = undefined
  }
}

function handleSearch() {
  pagination.current = 1
  fetchData()
}

function handleReset() {
  queryParams.module = undefined
  queryParams.action = undefined
  queryParams.startTime = undefined
  queryParams.endTime = undefined
  dateRange.value = undefined
  pagination.current = 1
  fetchData()
}

const handleTableChange: TableProps['onChange'] = (pag) => {
  pagination.current = pag.current || 1
  pagination.pageSize = pag.pageSize || 10
  fetchData()
}

function handleRowClick(record: OperationLogListItem) {
  return {
    style: { cursor: 'pointer' },
    onClick: async () => {
      try {
        const res = await operationLogApi.getDetail(record.id)
        if (res.success && res.data) {
          logDetail.value = res.data
          drawerVisible.value = true
        }
      } catch {
        // 错误已处理
      }
    }
  }
}

onMounted(() => {
  fetchData()
})
</script>

<style scoped>
.mb-4 {
  margin-bottom: 16px;
}
.json-content {
  margin: 0;
  padding: 12px;
  background: #f5f5f5;
  border-radius: 4px;
  font-size: 12px;
  max-height: 400px;
  overflow: auto;
  white-space: pre-wrap;
  word-break: break-all;
}
</style>
```

- [ ] **Step 3: 提交代码**

```bash
git add src/frontend/rbac-admin/src/views/system/operation-log/
git commit -m "feat(ui): add operation log management page"
```

---

## Task 4: 验证功能

**Files:**
- 无新增/修改

- [ ] **Step 1: 启动后端服务**

```bash
cd src/backend/Applications/PyraminxCube.Applications.WebApp && dotnet run
```

Expected: 服务启动成功，监听端口（默认 5000 或配置端口）

- [ ] **Step 2: 启动前端开发服务器**

```bash
cd src/frontend/rbac-admin && npm run dev
```

Expected: 前端服务启动成功

- [ ] **Step 3: 手动验证功能**

1. 访问前端地址，登录系统
2. 导航到 系统管理 > 操作日志
3. 验证列表加载正常
4. 验证筛选功能：选择模块、操作类型、时间范围
5. 验证分页功能
6. 点击表格行，验证详情抽屉打开
7. 验证 JSON 格式化展示

- [ ] **Step 4: 最终提交（如有遗漏修改）**

```bash
git status
# 如有未提交的修改，提交它们
git add -A
git commit -m "chore: final cleanup for operation log feature"
```

---

## 完成检查清单

- [ ] API 客户端创建完成
- [ ] 路由配置添加完成
- [ ] 页面组件创建完成
- [ ] 功能验证通过
- [ ] 代码已提交
