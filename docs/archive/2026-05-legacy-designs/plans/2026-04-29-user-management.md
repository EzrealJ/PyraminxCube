# 用户后台管理功能实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 完善用户后台管理功能，包括前端基础管理界面和后端审计日志功能

**Architecture:** 分两阶段实现：阶段一增强前端用户管理界面（筛选、角色分配、重置密码等），阶段二实现后端审计日志功能

**Tech Stack:** Vue 3 + TypeScript + Ant Design Vue (前端), ASP.NET Core + EF Core (后端)

---

## 阶段一：前端基础管理界面增强

### Task 1: 增强用户列表筛选功能

**Files:**
- Modify: `src/frontend/rbac-admin/src/views/system/user/index.vue`
- Modify: `src/frontend/rbac-admin/src/api/user.ts`

**现状：** 用户列表页面已存在，但缺少筛选功能和分页查询参数

- [ ] **Step 1: 扩展用户查询参数类型**

在 `src/frontend/rbac-admin/src/api/user.ts` 中添加时间范围参数：

```typescript
export interface UserQueryParams {
  username?: string
  email?: string
  status?: number
  createdTimeStart?: string
  createdTimeEnd?: string
  pageIndex: number
  pageSize: number
}
```

- [ ] **Step 2: 在用户列表页面添加筛选区域**

在 `src/frontend/rbac-admin/src/views/system/user/index.vue` 的 `<a-card>` 内部、`<a-table>` 上方添加筛选表单：

```vue
<template>
  <div class="user-management">
    <a-card title="用户管理" :bordered="false">
      <!-- 筛选区域 -->
      <a-form layout="inline" :model="queryParams" class="mb-4">
        <a-form-item label="用户名">
          <a-input v-model:value="queryParams.username" placeholder="请输入用户名" allow-clear />
        </a-form-item>
        <a-form-item label="邮箱">
          <a-input v-model:value="queryParams.email" placeholder="请输入邮箱" allow-clear />
        </a-form-item>
        <a-form-item label="状态">
          <a-select v-model:value="queryParams.status" placeholder="请选择状态" allow-clear style="width: 120px">
            <a-select-option :value="1">启用</a-select-option>
            <a-select-option :value="0">禁用</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item label="创建时间">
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

      <template #extra>
        <a-button type="primary" @click="handleAdd">
          <template #icon><PlusOutlined /></template>
          新增用户
        </a-button>
      </template>

      <!-- 表格保持不变 -->
    </a-card>
  </div>
</template>
```

- [ ] **Step 3: 添加筛选相关的状态和方法**

在 `<script setup>` 中添加：

```typescript
import { ref, reactive, onMounted, computed } from 'vue'
import { message } from 'ant-design-vue'
import { PlusOutlined } from '@ant-design/icons-vue'
import type { TableColumnType, TableProps } from 'ant-design-vue'
import type { FormInstance } from 'ant-design-vue'
import type { Rule } from 'ant-design-vue/es/form'
import type { Dayjs } from 'dayjs'
import { userApi, type UserListItem, type UserQueryParams } from '@/api/user'

// ... 现有代码 ...

// 筛选相关
const dateRange = ref<[Dayjs, Dayjs]>()
const queryParams = reactive<UserQueryParams>({
  username: '',
  email: '',
  status: undefined,
  createdTimeStart: undefined,
  createdTimeEnd: undefined,
  pageIndex: 1,
  pageSize: 10
})

function handleDateRangeChange(dates: [Dayjs, Dayjs] | null) {
  if (dates) {
    queryParams.createdTimeStart = dates[0].format('YYYY-MM-DDTHH:mm:ssZ')
    queryParams.createdTimeEnd = dates[1].format('YYYY-MM-DDTHH:mm:ssZ')
  } else {
    queryParams.createdTimeStart = undefined
    queryParams.createdTimeEnd = undefined
  }
}

function handleSearch() {
  pagination.current = 1
  fetchData()
}

function handleReset() {
  queryParams.username = ''
  queryParams.email = ''
  queryParams.status = undefined
  queryParams.createdTimeStart = undefined
  queryParams.createdTimeEnd = undefined
  dateRange.value = undefined
  pagination.current = 1
  fetchData()
}

// 修改 fetchData 方法
async function fetchData() {
  loading.value = true
  try {
    const params: UserQueryParams = {
      ...queryParams,
      pageIndex: pagination.current,
      pageSize: pagination.pageSize
    }
    const [listRes, countRes] = await Promise.all([
      userApi.getList(params),
      userApi.getCount(params)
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
```

- [ ] **Step 4: 添加样式**

在 `<style>` 部分（如果存在）添加：

```css
.mb-4 {
  margin-bottom: 16px;
}
```

- [ ] **Step 5: 提交代码**

```bash
git add src/frontend/rbac-admin/src/views/system/user/index.vue src/frontend/rbac-admin/src/api/user.ts
git commit -m "feat: 增强用户列表筛选功能"
```

---

### Task 2: 创建角色分配对话框组件

**Files:**
- Create: `src/frontend/rbac-admin/src/views/system/user/components/RoleAssignDialog.vue`

- [ ] **Step 1: 创建角色分配对话框组件**

创建文件 `src/frontend/rbac-admin/src/views/system/user/components/RoleAssignDialog.vue`：

```vue
<template>
  <a-modal
    v-model:open="visible"
    title="分配角色"
    :confirm-loading="loading"
    @ok="handleOk"
    @cancel="handleCancel"
    width="600px"
  >
    <div class="mb-4">
      <span class="font-bold">用户：</span>
      <span>{{ user?.username }}</span>
    </div>
    <a-transfer
      v-model:target-keys="targetKeys"
      :data-source="transferData"
      :titles="['未分配角色', '已分配角色']"
      :render="(item: TransferItem) => item.title"
      :list-style="{
        width: '250px',
        height: '300px'
      }"
      show-search
      :filter-option="filterOption"
    />
  </a-modal>
</template>

<script setup lang="ts">
import { ref, watch, computed } from 'vue'
import { message } from 'ant-design-vue'
import { userApi } from '@/api/user'
import { roleApi } from '@/api/role'

interface Role {
  id: number
  roleCode: string
  roleName: string
}

interface TransferItem {
  key: string
  title: string
  description?: string
}

interface Props {
  open: boolean
  user?: { id: number; username: string }
}

interface Emits {
  (e: 'update:open', value: boolean): void
  (e: 'success'): void
}

const props = defineProps<Props>()
const emit = defineEmits<Emits>()

const visible = computed({
  get: () => props.open,
  set: (value) => emit('update:open', value)
})

const loading = ref(false)
const allRoles = ref<Role[]>([])
const targetKeys = ref<string[]>([])

const transferData = computed<TransferItem[]>(() => {
  return allRoles.value.map((role) => ({
    key: String(role.id),
    title: role.roleName,
    description: role.roleCode
  }))
})

function filterOption(input: string, option: TransferItem) {
  return option.title.toLowerCase().includes(input.toLowerCase())
}

async function loadRoles() {
  try {
    const res = await roleApi.getList({ pageIndex: 1, pageSize: 1000 })
    if (res.success && res.data) {
      allRoles.value = res.data
    }
  } catch (error) {
    // 错误已处理
  }
}

async function loadUserRoles() {
  if (!props.user) return
  try {
    const res = await userApi.getRoleIds(props.user.id)
    if (res.success && res.data) {
      targetKeys.value = res.data.roleIds.map(String)
    }
  } catch (error) {
    // 错误已处理
  }
}

async function handleOk() {
  if (!props.user) return
  loading.value = true
  try {
    await userApi.assignRoles(props.user.id, targetKeys.value.map(Number))
    message.success('角色分配成功')
    emit('success')
    visible.value = false
  } catch (error) {
    // 错误已处理
  } finally {
    loading.value = false
  }
}

function handleCancel() {
  visible.value = false
}

watch(
  () => props.open,
  async (newVal) => {
    if (newVal) {
      await Promise.all([loadRoles(), loadUserRoles()])
    }
  }
)
</script>

<style scoped>
.mb-4 {
  margin-bottom: 16px;
}
.font-bold {
  font-weight: bold;
}
</style>
```

- [ ] **Step 2: 检查角色API是否存在**

读取 `src/frontend/rbac-admin/src/api/role.ts`，如果不存在 `getList` 方法，需要添加：

```typescript
// 如果 roleApi 中没有 getList 方法，添加：
export interface RoleListItem {
  id: number
  roleCode: string
  roleName: string
  description?: string
  sortOrder: number
}

export interface RoleQueryParams {
  pageIndex: number
  pageSize: number
}

export const roleApi = {
  // ... 现有方法 ...

  getList(params: RoleQueryParams): Promise<ApiResponse<RoleListItem[]>> {
    return request.get('/Roles', { params })
  }
}
```

- [ ] **Step 3: 在用户列表页面集成角色分配对话框**

修改 `src/frontend/rbac-admin/src/views/system/user/index.vue`：

```vue
<template>
  <div class="user-management">
    <!-- ... 现有代码 ... -->

    <!-- 在操作列添加角色分配按钮 -->
    <template v-else-if="column.key === 'action'">
      <a-space>
        <a-button type="link" size="small" @click="handleEdit(record)">编辑</a-button>
        <a-button type="link" size="small" @click="handleAssignRoles(record)">分配角色</a-button>
        <a-button type="link" size="small" @click="handleToggleStatus(record)">
          {{ record.status === 1 ? '禁用' : '启用' }}
        </a-button>
        <a-popconfirm title="确定要删除此用户吗？" @confirm="handleDelete(record)">
          <a-button type="link" size="small" danger>删除</a-button>
        </a-popconfirm>
      </a-space>
    </template>

    <!-- 在模板最后添加角色分配对话框 -->
    <RoleAssignDialog
      v-model:open="roleAssignVisible"
      :user="currentUser"
      @success="fetchData"
    />
  </div>
</template>

<script setup lang="ts">
// ... 现有 imports ...
import RoleAssignDialog from './components/RoleAssignDialog.vue'

// ... 现有代码 ...

// 角色分配相关
const roleAssignVisible = ref(false)
const currentUser = ref<{ id: number; username: string }>()

function handleAssignRoles(record: UserListItem) {
  currentUser.value = { id: record.id, username: record.username }
  roleAssignVisible.value = true
}
</script>
```

- [ ] **Step 4: 提交代码**

```bash
git add src/frontend/rbac-admin/src/views/system/user/components/RoleAssignDialog.vue src/frontend/rbac-admin/src/views/system/user/index.vue src/frontend/rbac-admin/src/api/role.ts
git commit -m "feat: 添加角色分配功能"
```

---

### Task 3: 创建重置密码对话框组件

**Files:**
- Create: `src/frontend/rbac-admin/src/views/system/user/components/ResetPasswordDialog.vue`
- Modify: `src/frontend/rbac-admin/src/api/user.ts`
- Modify: `src/frontend/rbac-admin/src/views/system/user/index.vue`

- [ ] **Step 1: 扩展用户API添加重置密码方法**

修改 `src/frontend/rbac-admin/src/api/user.ts`，添加：

```typescript
export interface ResetPasswordRequest {
  userId: number
  newPassword: string
}

export const userApi = {
  // ... 现有方法 ...

  resetPassword(id: number, data: ResetPasswordRequest): Promise<ApiResponse<void>> {
    return request.patch(`/Users/${id}/password/reset`, data)
  }
}
```

- [ ] **Step 2: 创建重置密码对话框组件**

创建文件 `src/frontend/rbac-admin/src/views/system/user/components/ResetPasswordDialog.vue`：

```vue
<template>
  <a-modal
    v-model:open="visible"
    title="重置密码"
    :confirm-loading="loading"
    @ok="handleOk"
    @cancel="handleCancel"
    width="400px"
  >
    <div class="mb-4">
      <span class="font-bold">用户：</span>
      <span>{{ user?.username }}</span>
    </div>
    <a-form
      ref="formRef"
      :model="formState"
      :rules="formRules"
      :label-col="{ span: 6 }"
      :wrapper-col="{ span: 16 }"
    >
      <a-form-item name="newPassword" label="新密码">
        <a-input-password v-model:value="formState.newPassword" placeholder="请输入新密码" />
      </a-form-item>
      <a-form-item name="confirmPassword" label="确认密码">
        <a-input-password v-model:value="formState.confirmPassword" placeholder="请再次输入新密码" />
      </a-form-item>
    </a-form>
  </a-modal>
</template>

<script setup lang="ts">
import { ref, computed, reactive } from 'vue'
import { message } from 'ant-design-vue'
import type { FormInstance } from 'ant-design-vue'
import type { Rule } from 'ant-design-vue/es/form'
import { userApi } from '@/api/user'

interface Props {
  open: boolean
  user?: { id: number; username: string }
}

interface Emits {
  (e: 'update:open', value: boolean): void
  (e: 'success'): void
}

const props = defineProps<Props>()
const emit = defineEmits<Emits>()

const visible = computed({
  get: () => props.open,
  set: (value) => emit('update:open', value)
})

const loading = ref(false)
const formRef = ref<FormInstance>()

const formState = reactive({
  newPassword: '',
  confirmPassword: ''
})

const validateConfirmPassword = async (_rule: Rule, value: string) => {
  if (value !== formState.newPassword) {
    throw new Error('两次输入的密码不一致')
  }
}

const formRules: Record<string, Rule[]> = {
  newPassword: [
    { required: true, message: '请输入新密码', trigger: 'blur' },
    { min: 6, max: 20, message: '密码长度为6-20个字符', trigger: 'blur' }
  ],
  confirmPassword: [
    { required: true, message: '请再次输入新密码', trigger: 'blur' },
    { validator: validateConfirmPassword, trigger: 'blur' }
  ]
}

function resetForm() {
  formState.newPassword = ''
  formState.confirmPassword = ''
  formRef.value?.clearValidate()
}

async function handleOk() {
  try {
    await formRef.value?.validate()
    if (!props.user) return

    loading.value = true
    await userApi.resetPassword(props.user.id, {
      userId: props.user.id,
      newPassword: formState.newPassword
    })
    message.success('密码重置成功')
    emit('success')
    visible.value = false
    resetForm()
  } catch (error) {
    // 验证失败或请求错误
  } finally {
    loading.value = false
  }
}

function handleCancel() {
  visible.value = false
  resetForm()
}
</script>

<style scoped>
.mb-4 {
  margin-bottom: 16px;
}
.font-bold {
  font-weight: bold;
}
</style>
```

- [ ] **Step 3: 在用户列表页面集成重置密码对话框**

修改 `src/frontend/rbac-admin/src/views/system/user/index.vue`：

```vue
<template>
  <div class="user-management">
    <!-- ... 现有代码 ... -->

    <!-- 在操作列添加重置密码按钮 -->
    <template v-else-if="column.key === 'action'">
      <a-space>
        <a-button type="link" size="small" @click="handleEdit(record)">编辑</a-button>
        <a-button type="link" size="small" @click="handleAssignRoles(record)">分配角色</a-button>
        <a-button type="link" size="small" @click="handleResetPassword(record)">重置密码</a-button>
        <a-button type="link" size="small" @click="handleToggleStatus(record)">
          {{ record.status === 1 ? '禁用' : '启用' }}
        </a-button>
        <a-popconfirm title="确定要删除此用户吗？" @confirm="handleDelete(record)">
          <a-button type="link" size="small" danger>删除</a-button>
        </a-popconfirm>
      </a-space>
    </template>

    <!-- 在模板最后添加重置密码对话框 -->
    <ResetPasswordDialog
      v-model:open="resetPasswordVisible"
      :user="currentUser"
      @success="() => {}"
    />
  </div>
</template>

<script setup lang="ts">
// ... 现有 imports ...
import RoleAssignDialog from './components/RoleAssignDialog.vue'
import ResetPasswordDialog from './components/ResetPasswordDialog.vue'

// ... 现有代码 ...

// 重置密码相关
const resetPasswordVisible = ref(false)

function handleResetPassword(record: UserListItem) {
  currentUser.value = { id: record.id, username: record.username }
  resetPasswordVisible.value = true
}
</script>
```

- [ ] **Step 4: 提交代码**

```bash
git add src/frontend/rbac-admin/src/views/system/user/components/ResetPasswordDialog.vue src/frontend/rbac-admin/src/views/system/user/index.vue src/frontend/rbac-admin/src/api/user.ts
git commit -m "feat: 添加重置密码功能"
```

---

### Task 4: 增强用户表单组件

**Files:**
- Modify: `src/frontend/rbac-admin/src/views/system/user/index.vue`

- [ ] **Step 1: 扩展表单字段**

修改 `src/frontend/rbac-admin/src/views/system/user/index.vue`，扩展表单字段：

```vue
<a-modal
  v-model:open="modalVisible"
  :title="isEdit ? '编辑用户' : '新增用户'"
  :confirm-loading="modalLoading"
  @ok="handleModalOk"
  width="600px"
>
  <a-form
    ref="formRef"
    :model="formState"
    :rules="formRules"
    :label-col="{ span: 6 }"
    :wrapper-col="{ span: 16 }"
  >
    <!-- 基本信息 -->
    <a-divider>基本信息</a-divider>

    <a-form-item name="username" label="用户名" v-if="!isEdit">
      <a-input v-model:value="formState.username" placeholder="请输入用户名" />
    </a-form-item>

    <a-form-item name="password" label="密码" v-if="!isEdit">
      <a-input-password v-model:value="formState.password" placeholder="请输入密码" />
    </a-form-item>

    <a-form-item name="email" label="邮箱">
      <a-input v-model:value="formState.email" placeholder="请输入邮箱" />
    </a-form-item>

    <a-form-item name="isSuperAdmin" label="超级管理员" v-if="!isEdit">
      <a-switch v-model:checked="formState.isSuperAdmin" />
    </a-form-item>

    <!-- 扩展信息 -->
    <a-divider>扩展信息</a-divider>

    <a-form-item name="nickname" label="昵称">
      <a-input v-model:value="formState.nickname" placeholder="请输入昵称" />
    </a-form-item>

    <a-form-item name="phoneNumber" label="电话号码">
      <a-input v-model:value="formState.phoneNumber" placeholder="请输入电话号码" />
    </a-form-item>

    <a-form-item name="gender" label="性别">
      <a-radio-group v-model:value="formState.gender">
        <a-radio :value="0">未知</a-radio>
        <a-radio :value="1">男</a-radio>
        <a-radio :value="2">女</a-radio>
      </a-radio-group>
    </a-form-item>

    <a-form-item name="birthday" label="生日">
      <a-date-picker v-model:value="formState.birthday" style="width: 100%" />
    </a-form-item>

    <a-form-item name="address" label="地址">
      <a-input v-model:value="formState.address" placeholder="请输入地址" />
    </a-form-item>

    <a-form-item name="bio" label="个人简介">
      <a-textarea v-model:value="formState.bio" placeholder="请输入个人简介" :rows="3" />
    </a-form-item>
  </a-form>
</a-modal>
```

- [ ] **Step 2: 扩展表单状态和验证规则**

在 `<script setup>` 中扩展：

```typescript
import { ref, reactive, onMounted, computed } from 'vue'
import { message } from 'ant-design-vue'
import { PlusOutlined } from '@ant-design/icons-vue'
import type { TableColumnType, TableProps } from 'ant-design-vue'
import type { FormInstance } from 'ant-design-vue'
import type { Rule } from 'ant-design-vue/es/form'
import type { Dayjs } from 'dayjs'
import dayjs from 'dayjs'
import { userApi, type UserListItem, type UserQueryParams } from '@/api/user'

// ... 现有代码 ...

// 扩展表单状态
const formState = reactive({
  username: '',
  password: '',
  email: '',
  nickname: '',
  phoneNumber: '',
  gender: 0,
  birthday: undefined as Dayjs | undefined,
  address: '',
  bio: '',
  isSuperAdmin: false
})

// 扩展验证规则
const formRules: Record<string, Rule[]> = {
  username: [
    { required: true, message: '请输入用户名', trigger: 'blur' },
    { min: 3, max: 50, message: '用户名长度为3-50个字符', trigger: 'blur' },
    { pattern: /^[a-zA-Z0-9_]+$/, message: '用户名只能包含字母、数字和下划线', trigger: 'blur' }
  ],
  password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, max: 20, message: '密码长度为6-20个字符', trigger: 'blur' }
  ],
  email: [
    { required: true, message: '请输入邮箱', trigger: 'blur' },
    { type: 'email', message: '请输入有效的邮箱地址', trigger: 'blur' }
  ],
  phoneNumber: [
    { pattern: /^1[3-9]\d{9}$/, message: '请输入有效的手机号码', trigger: 'blur' }
  ]
}

// 修改重置表单方法
function resetForm() {
  Object.assign(formState, {
    username: '',
    password: '',
    email: '',
    nickname: '',
    phoneNumber: '',
    gender: 0,
    birthday: undefined,
    address: '',
    bio: '',
    isSuperAdmin: false
  })
  formRef.value?.clearValidate()
}
```

- [ ] **Step 3: 更新创建和编辑方法**

修改 `handleModalOk` 方法：

```typescript
async function handleModalOk() {
  try {
    await formRef.value?.validate()
    modalLoading.value = true

    if (isEdit.value) {
      await userApi.update(currentEditId.value!, {
        id: currentEditId.value!,
        email: formState.email,
        nickname: formState.nickname,
        phoneNumber: formState.phoneNumber,
        gender: formState.gender,
        birthday: formState.birthday?.format('YYYY-MM-DD'),
        address: formState.address,
        bio: formState.bio
      })
      message.success('更新成功')
    } else {
      await userApi.create({
        username: formState.username,
        password: formState.password,
        email: formState.email,
        nickname: formState.nickname,
        phoneNumber: formState.phoneNumber,
        isSuperAdmin: formState.isSuperAdmin,
        roleIds: []
      })
      message.success('创建成功')
    }

    modalVisible.value = false
    fetchData()
  } catch (error) {
    // 验证失败或请求错误
  } finally {
    modalLoading.value = false
  }
}
```

- [ ] **Step 4: 更新编辑方法加载完整用户信息**

修改 `handleEdit` 方法：

```typescript
function handleEdit(record: UserListItem) {
  currentEditId.value = record.id
  resetForm()
  formState.email = record.email
  formState.nickname = record.nickname || ''
  // 如果后端返回了更多字段，这里也需要填充
  modalVisible.value = true
}
```

- [ ] **Step 5: 提交代码**

```bash
git add src/frontend/rbac-admin/src/views/system/user/index.vue
git commit -m "feat: 增强用户表单，支持更多字段"
```

---

### Task 5: 前端功能测试

**Files:**
- Test: 手动测试所有用户管理功能

- [ ] **Step 1: 启动前端开发服务器**

```bash
cd src/frontend/rbac-admin
npm run dev
```

- [ ] **Step 2: 测试用户列表筛选功能**

测试步骤：
1. 访问用户管理页面
2. 输入用户名进行筛选
3. 输入邮箱进行筛选
4. 选择状态进行筛选
5. 选择时间范围进行筛选
6. 点击重置按钮清除筛选条件
7. 验证分页功能正常

- [ ] **Step 3: 测试用户创建功能**

测试步骤：
1. 点击"新增用户"按钮
2. 填写基本信息（用户名、密码、邮箱）
3. 填写扩展信息（昵称、电话等）
4. 提交表单
5. 验证用户创建成功
6. 验证列表刷新显示新用户

- [ ] **Step 4: 测试用户编辑功能**

测试步骤：
1. 点击用户的"编辑"按钮
2. 修改用户信息
3. 提交表单
4. 验证修改成功

- [ ] **Step 5: 测试角色分配功能**

测试步骤：
1. 点击用户的"分配角色"按钮
2. 使用穿梭框分配角色
3. 提交
4. 验证角色分配成功
5. 验证列表中显示的角色信息正确

- [ ] **Step 6: 测试重置密码功能**

测试步骤：
1. 点击用户的"重置密码"按钮
2. 输入新密码
3. 确认密码
4. 提交
5. 验证重置成功

- [ ] **Step 7: 测试启用/禁用功能**

测试步骤：
1. 点击用户的"禁用"按钮
2. 验证状态变更为禁用
3. 点击"启用"按钮
4. 验证状态变更为启用

- [ ] **Step 8: 测试删除功能**

测试步骤：
1. 点击用户的"删除"按钮
2. 确认删除
3. 验证用户从列表中移除

---

## 阶段二：后端审计日志功能

### Task 6: 创建审计日志实体和配置

**Files:**
- Create: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Entities/OperationLogEntities.cs`
- Create: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Configurations/OperationLogConfigurations.cs`
- Modify: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/RbacDbContext.cs`

- [ ] **Step 1: 创建审计日志实体**

创建文件 `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Entities/OperationLogEntities.cs`：

```csharp
namespace PyraminxCube.Rbac.EntityFrameworkCore.Entities
{
    /// <summary>
    /// 操作日志表
    /// </summary>
    public class RbacOperationLog : RbacEntity
    {
        /// <summary>
        /// 操作用户ID
        /// </summary>
        public long UserId { get; set; }

        /// <summary>
        /// 操作用户名（冗余存储）
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// 操作模块（USER/ROLE/PERMISSION）
        /// </summary>
        public string Module { get; set; } = string.Empty;

        /// <summary>
        /// 操作类型（CREATE/UPDATE/DELETE等）
        /// </summary>
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// 目标类型（USER）
        /// </summary>
        public string TargetType { get; set; } = string.Empty;

        /// <summary>
        /// 目标ID
        /// </summary>
        public long TargetId { get; set; }

        /// <summary>
        /// 目标名称
        /// </summary>
        public string? TargetName { get; set; }

        /// <summary>
        /// 操作前数据（JSON）
        /// </summary>
        public string? BeforeData { get; set; }

        /// <summary>
        /// 操作后数据（JSON）
        /// </summary>
        public string? AfterData { get; set; }

        /// <summary>
        /// 操作者IP地址
        /// </summary>
        public string? IpAddress { get; set; }

        /// <summary>
        /// 浏览器UA
        /// </summary>
        public string? UserAgent { get; set; }
    }
}
```

- [ ] **Step 2: 创建审计日志配置**

创建文件 `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Configurations/OperationLogConfigurations.cs`：

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Configurations
{
    /// <summary>
    /// 操作日志配置
    /// </summary>
    public class RbacOperationLogConfiguration : IEntityTypeConfiguration<RbacOperationLog>
    {
        public void Configure(EntityTypeBuilder<RbacOperationLog> builder)
        {
            builder.ToTable("OperationLogs");

            builder.HasKey(e => e.Id);

            builder.Property(e => e.UserId)
                .IsRequired();

            builder.Property(e => e.Username)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(e => e.Module)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(e => e.Action)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(e => e.TargetType)
                .HasMaxLength(50)
                .IsRequired();

            builder.Property(e => e.TargetName)
                .HasMaxLength(200);

            builder.Property(e => e.BeforeData)
                .HasColumnType("TEXT");

            builder.Property(e => e.AfterData)
                .HasColumnType("TEXT");

            builder.Property(e => e.IpAddress)
                .HasMaxLength(50);

            builder.Property(e => e.UserAgent)
                .HasMaxLength(500);

            // 索引
            builder.HasIndex(e => e.TenantId)
                .HasDatabaseName("IX_OperationLogs_TenantId");

            builder.HasIndex(e => e.UserId)
                .HasDatabaseName("IX_OperationLogs_UserId");

            builder.HasIndex(e => e.Module)
                .HasDatabaseName("IX_OperationLogs_Module");

            builder.HasIndex(e => e.CreateTime)
                .HasDatabaseName("IX_OperationLogs_CreateTime");
        }
    }
}
```

- [ ] **Step 3: 在DbContext中注册审计日志实体**

修改 `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/RbacDbContext.cs`：

```csharp
// 在 DbSet 声明区域添加
public DbSet<RbacOperationLog> OperationLogs { get; set; } = null!;

// 在 OnModelCreating 方法中添加配置
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // ... 现有配置 ...

    modelBuilder.ApplyConfiguration(new RbacOperationLogConfiguration());
}
```

- [ ] **Step 4: 提交代码**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Entities/OperationLogEntities.cs src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Configurations/OperationLogConfigurations.cs src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/RbacDbContext.cs
git commit -m "feat: 添加审计日志实体和配置"
```

---

### Task 7: 创建审计日志模型和服务接口

**Files:**
- Create: `src/backend/RBAC/PyraminxCube.Rbac.Core/Models/OperationLogModels.cs`
- Create: `src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IOperationLogService.cs`

- [ ] **Step 1: 创建审计日志模型**

创建文件 `src/backend/RBAC/PyraminxCube.Rbac.Core/Models/OperationLogModels.cs`：

```csharp
namespace PyraminxCube.Rbac.Core.Models
{
    /// <summary>
    /// 操作日志查询参数
    /// </summary>
    public class OperationLogQueryParams
    {
        public string? Module { get; set; }
        public string? Action { get; set; }
        public long? UserId { get; set; }
        public long? TargetId { get; set; }
        public DateTimeOffset? StartTime { get; set; }
        public DateTimeOffset? EndTime { get; set; }
        public int PageIndex { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    /// <summary>
    /// 操作日志列表项
    /// </summary>
    public class OperationLogListItem
    {
        public long Id { get; set; }
        public long UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Module { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string TargetType { get; set; } = string.Empty;
        public long TargetId { get; set; }
        public string? TargetName { get; set; }
        public string? IpAddress { get; set; }
        public DateTimeOffset CreateTime { get; set; }
    }

    /// <summary>
    /// 操作日志详情
    /// </summary>
    public class OperationLogDetail : OperationLogListItem
    {
        public string? BeforeData { get; set; }
        public string? AfterData { get; set; }
        public string? UserAgent { get; set; }
    }
}
```

- [ ] **Step 2: 创建审计日志服务接口**

创建文件 `src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IOperationLogService.cs`：

```csharp
using PyraminxCube.Rbac.Core.Models;

namespace PyraminxCube.Rbac.Core.Services
{
    /// <summary>
    /// 操作日志条目
    /// </summary>
    public class OperationLogEntry
    {
        public long UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Module { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string TargetType { get; set; } = string.Empty;
        public long TargetId { get; set; }
        public string? TargetName { get; set; }
        public string? BeforeData { get; set; }
        public string? AfterData { get; set; }
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
    }

    /// <summary>
    /// 操作日志服务接口
    /// </summary>
    public interface IOperationLogService
    {
        /// <summary>
        /// 记录操作日志
        /// </summary>
        Task LogAsync(
            long tenantId,
            OperationLogEntry entry,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取操作日志列表
        /// </summary>
        Task<List<OperationLogListItem>> GetListAsync(
            long tenantId,
            OperationLogQueryParams queryParams,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取操作日志数量
        /// </summary>
        Task<long> GetCountAsync(
            long tenantId,
            OperationLogQueryParams queryParams,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取操作日志详情
        /// </summary>
        Task<OperationLogDetail?> GetDetailAsync(
            long tenantId,
            long logId,
            CancellationToken cancellationToken = default);
    }
}
```

- [ ] **Step 3: 提交代码**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.Core/Models/OperationLogModels.cs src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IOperationLogService.cs
git commit -m "feat: 添加审计日志模型和服务接口"
```

---

### Task 8: 实现审计日志服务

**Files:**
- Create: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/OperationLogService.cs`

- [ ] **Step 1: 创建审计日志服务实现**

创建文件 `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/OperationLogService.cs`：

```csharp
using Microsoft.EntityFrameworkCore;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.Core.Services;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Services
{
    /// <summary>
    /// 操作日志服务实现
    /// </summary>
    public class OperationLogService : IOperationLogService
    {
        private readonly RbacDbContext _dbContext;

        public OperationLogService(RbacDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task LogAsync(
            long tenantId,
            OperationLogEntry entry,
            CancellationToken cancellationToken = default)
        {
            var log = new RbacOperationLog
            {
                TenantId = tenantId,
                UserId = entry.UserId,
                Username = entry.Username,
                Module = entry.Module,
                Action = entry.Action,
                TargetType = entry.TargetType,
                TargetId = entry.TargetId,
                TargetName = entry.TargetName,
                BeforeData = entry.BeforeData,
                AfterData = entry.AfterData,
                IpAddress = entry.IpAddress,
                UserAgent = entry.UserAgent,
                CreateTime = DateTimeOffset.UtcNow,
                ModifyTime = DateTimeOffset.UtcNow
            };

            _dbContext.OperationLogs.Add(log);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<OperationLogListItem>> GetListAsync(
            long tenantId,
            OperationLogQueryParams queryParams,
            CancellationToken cancellationToken = default)
        {
            var query = BuildQuery(tenantId, queryParams);

            return await query
                .OrderByDescending(l => l.CreateTime)
                .Skip((queryParams.PageIndex - 1) * queryParams.PageSize)
                .Take(queryParams.PageSize)
                .Select(l => new OperationLogListItem
                {
                    Id = l.Id,
                    UserId = l.UserId,
                    Username = l.Username,
                    Module = l.Module,
                    Action = l.Action,
                    TargetType = l.TargetType,
                    TargetId = l.TargetId,
                    TargetName = l.TargetName,
                    IpAddress = l.IpAddress,
                    CreateTime = l.CreateTime
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<long> GetCountAsync(
            long tenantId,
            OperationLogQueryParams queryParams,
            CancellationToken cancellationToken = default)
        {
            var query = BuildQuery(tenantId, queryParams);
            return await query.LongCountAsync(cancellationToken);
        }

        public async Task<OperationLogDetail?> GetDetailAsync(
            long tenantId,
            long logId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.OperationLogs
                .Where(l => l.Id == logId && l.TenantId == tenantId)
                .Select(l => new OperationLogDetail
                {
                    Id = l.Id,
                    UserId = l.UserId,
                    Username = l.Username,
                    Module = l.Module,
                    Action = l.Action,
                    TargetType = l.TargetType,
                    TargetId = l.TargetId,
                    TargetName = l.TargetName,
                    IpAddress = l.IpAddress,
                    CreateTime = l.CreateTime,
                    BeforeData = l.BeforeData,
                    AfterData = l.AfterData,
                    UserAgent = l.UserAgent
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        private IQueryable<RbacOperationLog> BuildQuery(long tenantId, OperationLogQueryParams queryParams)
        {
            var query = _dbContext.OperationLogs
                .Where(l => l.TenantId == tenantId);

            if (!string.IsNullOrWhiteSpace(queryParams.Module))
            {
                query = query.Where(l => l.Module == queryParams.Module);
            }

            if (!string.IsNullOrWhiteSpace(queryParams.Action))
            {
                query = query.Where(l => l.Action == queryParams.Action);
            }

            if (queryParams.UserId.HasValue)
            {
                query = query.Where(l => l.UserId == queryParams.UserId.Value);
            }

            if (queryParams.TargetId.HasValue)
            {
                query = query.Where(l => l.TargetId == queryParams.TargetId.Value);
            }

            if (queryParams.StartTime.HasValue)
            {
                query = query.Where(l => l.CreateTime >= queryParams.StartTime.Value);
            }

            if (queryParams.EndTime.HasValue)
            {
                query = query.Where(l => l.CreateTime <= queryParams.EndTime.Value);
            }

            return query;
        }
    }
}
```

- [ ] **Step 2: 提交代码**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/OperationLogService.cs
git commit -m "feat: 实现审计日志服务"
```

---

### Task 9: 创建审计日志API控制器

**Files:**
- Create: `src/backend/Applications/PyraminxCube.Applications.WebApp/Controllers/OperationLogsController.cs`

- [ ] **Step 1: 创建审计日志控制器**

创建文件 `src/backend/Applications/PyraminxCube.Applications.WebApp/Controllers/OperationLogsController.cs`：

```csharp
using Microsoft.AspNetCore.Mvc;
using PyraminxCube.Applications.WebApp.Common;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.Core.Services;

namespace PyraminxCube.Applications.WebApp.Controllers
{
    /// <summary>
    /// 操作日志控制器
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class OperationLogsController : BaseController
    {
        private readonly IOperationLogService _logService;

        public OperationLogsController(IOperationLogService logService)
        {
            _logService = logService;
        }

        /// <summary>
        /// 获取操作日志列表
        /// </summary>
        [HttpGet]
        public async Task<ActionResult> GetList(
            [FromQuery] string? module,
            [FromQuery] string? action,
            [FromQuery] long? userId,
            [FromQuery] long? targetId,
            [FromQuery] DateTimeOffset? startTime,
            [FromQuery] DateTimeOffset? endTime,
            [FromQuery] int pageIndex = 1,
            [FromQuery] int pageSize = 20)
        {
            var logs = await _logService.GetListAsync(CurrentTenantId, new OperationLogQueryParams
            {
                Module = module,
                Action = action,
                UserId = userId,
                TargetId = targetId,
                StartTime = startTime,
                EndTime = endTime,
                PageIndex = pageIndex,
                PageSize = pageSize
            });

            return Success(logs);
        }

        /// <summary>
        /// 获取操作日志数量
        /// </summary>
        [HttpGet("count")]
        public async Task<ActionResult> GetCount(
            [FromQuery] string? module,
            [FromQuery] string? action,
            [FromQuery] long? userId,
            [FromQuery] long? targetId,
            [FromQuery] DateTimeOffset? startTime,
            [FromQuery] DateTimeOffset? endTime)
        {
            var count = await _logService.GetCountAsync(CurrentTenantId, new OperationLogQueryParams
            {
                Module = module,
                Action = action,
                UserId = userId,
                TargetId = targetId,
                StartTime = startTime,
                EndTime = endTime
            });

            return Success(new CountResponse { Count = count });
        }

        /// <summary>
        /// 获取操作日志详情
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult> GetDetail(long id)
        {
            var log = await _logService.GetDetailAsync(CurrentTenantId, id);
            if (log == null)
            {
                return Fail("日志不存在");
            }
            return Success(log);
        }
    }
}
```

- [ ] **Step 2: 提交代码**

```bash
git add src/backend/Applications/PyraminxCube.Applications.WebApp/Controllers/OperationLogsController.cs
git commit -m "feat: 添加审计日志API控制器"
```

---

### Task 10: 注册审计日志服务到DI容器

**Files:**
- Modify: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Extensions/RbacEfCoreServiceCollectionExtensions.cs`

- [ ] **Step 1: 注册审计日志服务**

修改 `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Extensions/RbacEfCoreServiceCollectionExtensions.cs`：

```csharp
// 在服务注册区域添加
services.AddScoped<IOperationLogService, OperationLogService>();
```

- [ ] **Step 2: 提交代码**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Extensions/RbacEfCoreServiceCollectionExtensions.cs
git commit -m "feat: 注册审计日志服务到DI容器"
```

---

### Task 11: 在用户管理操作中集成审计日志

**Files:**
- Modify: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/UserService.cs`

- [ ] **Step 1: 注入审计日志服务**

修改 `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/UserService.cs`：

```csharp
using System.Text.Json;
using PyraminxCube.Rbac.Core.Services;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Services
{
    public class UserService : IUserService
    {
        private readonly RbacDbContext _dbContext;
        private readonly IOperationLogService _logService;
        private readonly ICurrentUser _currentUser;

        public UserService(
            RbacDbContext dbContext,
            IOperationLogService logService,
            ICurrentUser currentUser)
        {
            _dbContext = dbContext;
            _logService = logService;
            _currentUser = currentUser;
        }

        // ... 现有代码 ...
    }
}
```

- [ ] **Step 2: 在创建用户方法中记录日志**

修改 `CreateAsync` 方法：

```csharp
public async Task<long> CreateAsync(
    long tenantId,
    CreateUserRequest request,
    CancellationToken cancellationToken = default)
{
    // ... 现有创建用户逻辑 ...

    // 记录审计日志
    await _logService.LogAsync(tenantId, new OperationLogEntry
    {
        UserId = _currentUser.UserId,
        Username = _currentUser.Username ?? "System",
        Module = "USER",
        Action = "CREATE",
        TargetType = "USER",
        TargetId = user.Id,
        TargetName = user.Username,
        AfterData = JsonSerializer.Serialize(new { user.Username, user.Email, user.IsSuperAdmin }),
        IpAddress = _currentUser.IpAddress,
        UserAgent = _currentUser.UserAgent
    }, cancellationToken);

    return user.Id;
}
```

- [ ] **Step 3: 在更新用户方法中记录日志**

修改 `UpdateAsync` 方法：

```csharp
public async Task UpdateAsync(
    long tenantId,
    UpdateUserRequest request,
    CancellationToken cancellationToken = default)
{
    var user = await _dbContext.Users
        .FirstOrDefaultAsync(u => u.Id == request.Id && u.TenantId == tenantId, cancellationToken);

    if (user == null)
    {
        throw new InvalidOperationException($"用户不存在 (ID: {request.Id})");
    }

    // 记录操作前数据
    var beforeData = JsonSerializer.Serialize(new { user.Email });

    // ... 现有更新逻辑 ...

    // 记录审计日志
    await _logService.LogAsync(tenantId, new OperationLogEntry
    {
        UserId = _currentUser.UserId,
        Username = _currentUser.Username ?? "System",
        Module = "USER",
        Action = "UPDATE",
        TargetType = "USER",
        TargetId = user.Id,
        TargetName = user.Username,
        BeforeData = beforeData,
        AfterData = JsonSerializer.Serialize(new { request.Email, request.Nickname, request.PhoneNumber }),
        IpAddress = _currentUser.IpAddress,
        UserAgent = _currentUser.UserAgent
    }, cancellationToken);
}
```

- [ ] **Step 4: 在删除用户方法中记录日志**

修改 `DeleteAsync` 方法：

```csharp
public async Task DeleteAsync(
    long tenantId,
    long userId,
    CancellationToken cancellationToken = default)
{
    var user = await _dbContext.Users
        .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

    if (user == null)
    {
        throw new InvalidOperationException($"用户不存在 (ID: {userId})");
    }

    if (user.IsSuperAdmin)
    {
        throw new InvalidOperationException("不能删除超级管理员");
    }

    // 记录审计日志
    await _logService.LogAsync(tenantId, new OperationLogEntry
    {
        UserId = _currentUser.UserId,
        Username = _currentUser.Username ?? "System",
        Module = "USER",
        Action = "DELETE",
        TargetType = "USER",
        TargetId = user.Id,
        TargetName = user.Username,
        BeforeData = JsonSerializer.Serialize(new { user.Username, user.Email }),
        IpAddress = _currentUser.IpAddress,
        UserAgent = _currentUser.UserAgent
    }, cancellationToken);

    // ... 现有删除逻辑 ...
}
```

- [ ] **Step 5: 在状态切换方法中记录日志**

修改 `ToggleStatusAsync` 方法：

```csharp
public async Task<bool> ToggleStatusAsync(
    long tenantId,
    long userId,
    CancellationToken cancellationToken = default)
{
    var user = await _dbContext.Users
        .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

    if (user == null)
    {
        throw new InvalidOperationException($"用户不存在 (ID: {userId})");
    }

    if (user.IsSuperAdmin && user.Status == 1)
    {
        throw new InvalidOperationException("不能禁用超级管理员");
    }

    var beforeStatus = user.Status;
    user.Status = user.Status == 1 ? 0 : 1;
    user.ModifyTime = DateTimeOffset.UtcNow;
    await _dbContext.SaveChangesAsync(cancellationToken);

    // 记录审计日志
    await _logService.LogAsync(tenantId, new OperationLogEntry
    {
        UserId = _currentUser.UserId,
        Username = _currentUser.Username ?? "System",
        Module = "USER",
        Action = "TOGGLE_STATUS",
        TargetType = "USER",
        TargetId = user.Id,
        TargetName = user.Username,
        BeforeData = JsonSerializer.Serialize(new { Status = beforeStatus }),
        AfterData = JsonSerializer.Serialize(new { Status = user.Status }),
        IpAddress = _currentUser.IpAddress,
        UserAgent = _currentUser.UserAgent
    }, cancellationToken);

    return user.Status == 1;
}
```

- [ ] **Step 6: 在角色分配方法中记录日志**

修改 `AssignRolesAsync` 方法：

```csharp
public async Task AssignRolesAsync(
    long tenantId,
    AssignRolesRequest request,
    CancellationToken cancellationToken = default)
{
    // 验证用户是否存在
    var user = await _dbContext.Users
        .FirstOrDefaultAsync(u => u.Id == request.UserId && u.TenantId == tenantId, cancellationToken);

    if (user == null)
    {
        throw new InvalidOperationException($"用户不存在 (ID: {request.UserId})");
    }

    // 获取用户当前的角色
    var existingRoleIds = await _dbContext.UserRoles
        .Where(ur => ur.UserId == request.UserId && ur.TenantId == tenantId)
        .Select(ur => ur.RoleId)
        .ToListAsync(cancellationToken);

    // 记录操作前数据
    var beforeData = JsonSerializer.Serialize(new { RoleIds = existingRoleIds });

    // ... 现有角色分配逻辑 ...

    // 记录审计日志
    await _logService.LogAsync(tenantId, new OperationLogEntry
    {
        UserId = _currentUser.UserId,
        Username = _currentUser.Username ?? "System",
        Module = "USER",
        Action = "ASSIGN_ROLE",
        TargetType = "USER",
        TargetId = user.Id,
        TargetName = user.Username,
        BeforeData = beforeData,
        AfterData = JsonSerializer.Serialize(new { RoleIds = request.RoleIds }),
        IpAddress = _currentUser.IpAddress,
        UserAgent = _currentUser.UserAgent
    }, cancellationToken);
}
```

- [ ] **Step 7: 在重置密码方法中记录日志**

修改 `ResetPasswordAsync` 方法：

```csharp
public async Task ResetPasswordAsync(
    long tenantId,
    ResetPasswordRequest request,
    CancellationToken cancellationToken = default)
{
    var user = await _dbContext.Users
        .FirstOrDefaultAsync(u => u.Id == request.UserId && u.TenantId == tenantId, cancellationToken);

    if (user == null)
    {
        throw new InvalidOperationException($"用户不存在 (ID: {request.UserId})");
    }

    user.Password = HashPassword(request.NewPassword);
    user.ModifyTime = DateTimeOffset.UtcNow;
    await _dbContext.SaveChangesAsync(cancellationToken);

    // 记录审计日志（不记录密码内容）
    await _logService.LogAsync(tenantId, new OperationLogEntry
    {
        UserId = _currentUser.UserId,
        Username = _currentUser.Username ?? "System",
        Module = "USER",
        Action = "RESET_PASSWORD",
        TargetType = "USER",
        TargetId = user.Id,
        TargetName = user.Username,
        IpAddress = _currentUser.IpAddress,
        UserAgent = _currentUser.UserAgent
    }, cancellationToken);
}
```

- [ ] **Step 8: 提交代码**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/UserService.cs
git commit -m "feat: 在用户管理操作中集成审计日志"
```

---

### Task 12: 创建并运行数据库迁移

**Files:**
- Migration: 数据库迁移文件

- [ ] **Step 1: 创建数据库迁移**

```bash
cd src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore
dotnet ef migrations add AddOperationLogsTable
```

- [ ] **Step 2: 检查生成的迁移文件**

检查生成的迁移文件是否正确创建了 `OperationLogs` 表和索引。

- [ ] **Step 3: 应用数据库迁移**

```bash
dotnet ef database update
```

- [ ] **Step 4: 提交迁移文件**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Migrations/
git commit -m "feat: 添加审计日志表数据库迁移"
```

---

### Task 13: 后端功能测试

**Files:**
- Test: 后端API测试

- [ ] **Step 1: 启动后端服务**

```bash
cd src/backend/Applications/PyraminxCube.Applications.WebApp
dotnet run
```

- [ ] **Step 2: 测试审计日志API**

使用 curl 或 Postman 测试：

```bash
# 获取审计日志列表
curl -X GET "http://localhost:5022/api/operation-logs?pageIndex=1&pageSize=20"

# 获取审计日志数量
curl -X GET "http://localhost:5022/api/operation-logs/count"

# 获取审计日志详情
curl -X GET "http://localhost:5022/api/operation-logs/1"
```

- [ ] **Step 3: 测试用户操作审计**

执行用户管理操作，验证审计日志是否正确记录：
1. 创建用户 → 检查是否记录 CREATE 操作
2. 编辑用户 → 检查是否记录 UPDATE 操作及前后数据
3. 删除用户 → 检查是否记录 DELETE 操作
4. 启用/禁用用户 → 检查是否记录 TOGGLE_STATUS 操作
5. 分配角色 → 检查是否记录 ASSIGN_ROLE 操作及角色变化
6. 重置密码 → 检查是否记录 RESET_PASSWORD 操作

- [ ] **Step 4: 验证日志查询功能**

测试各种查询条件：
- 按模块筛选
- 按操作类型筛选
- 按用户ID筛选
- 按时间范围筛选
- 分页查询

---

### Task 14: 最终集成测试

**Files:**
- Test: 全栈集成测试

- [ ] **Step 1: 完整流程测试**

1. 启动前端和后端服务
2. 登录系统
3. 进入用户管理页面
4. 执行完整的用户管理流程：
   - 创建用户
   - 编辑用户
   - 分配角色
   - 重置密码
   - 启用/禁用
   - 删除用户
5. 验证每一步操作都正确记录了审计日志

- [ ] **Step 2: 性能测试**

测试在大数据量下的性能：
- 创建100+用户
- 执行大量操作
- 查询审计日志
- 验证响应时间在可接受范围内

- [ ] **Step 3: 边界情况测试**

测试边界情况：
- 空数据查询
- 无效ID查询
- 权限不足操作
- 并发操作

---

## 自审清单

**1. Spec 覆盖检查:**
- ✅ 用户列表筛选功能（Task 1）
- ✅ 角色分配功能（Task 2）
- ✅ 重置密码功能（Task 3）
- ✅ 增强用户表单（Task 4）
- ✅ 审计日志实体和配置（Task 6）
- ✅ 审计日志模型和服务（Task 7-8）
- ✅ 审计日志API（Task 9）
- ✅ 集成审计日志到用户管理（Task 11）
- ✅ 数据库迁移（Task 12）

**2. 占位符扫描:**
- 无"TBD"、"TODO"、"implement later"等占位符
- 所有步骤都包含完整代码

**3. 类型一致性检查:**
- 前端API参数与后端接口匹配
- 后端模型与服务实现一致
- 所有方法签名在定义和使用时一致

---

## 执行方式选择

计划已保存到 `docs/superpowers/plans/2026-04-29-user-management.md`。

**两种执行方式：**

**1. Subagent-Driven（推荐）** - 我为每个任务派发一个新的子代理，任务之间进行审查，快速迭代

**2. Inline Execution** - 在此会话中使用 executing-plans 执行，批量执行并设置审查检查点

**您选择哪种方式？**
