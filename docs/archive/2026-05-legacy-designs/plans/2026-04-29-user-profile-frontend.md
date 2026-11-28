# 用户个人资料管理前端实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 实现用户个人资料管理功能的前端界面，包括查看资料、修改资料和修改密码。

**Architecture:** 新增 profile API 模块、类型定义和个人资料页面，添加路由配置。

**Tech Stack:** Vue 3, TypeScript, Ant Design Vue

---

## 文件结构

| 文件 | 操作 | 职责 |
|------|------|------|
| `src/frontend/rbac-admin/src/types/profile.d.ts` | 创建 | 个人资料类型定义 |
| `src/frontend/rbac-admin/src/api/profile.ts` | 创建 | 个人资料 API |
| `src/frontend/rbac-admin/src/views/profile/index.vue` | 创建 | 个人资料页面 |
| `src/frontend/rbac-admin/src/router/routes.ts` | 修改 | 添加个人资料路由 |

---

### Task 1: 创建个人资料类型定义

**Files:**
- Create: `src/frontend/rbac-admin/src/types/profile.d.ts`

- [ ] **Step 1: 创建 profile.d.ts 文件**

```typescript
/**
 * 用户资料
 */
export interface UserProfileDto {
  id: number
  username: string
  email: string
  avatar?: string
  nickname?: string
  phoneNumber?: string
  gender: number  // 0-未知, 1-男, 2-女
  birthday?: string
  address?: string
  bio?: string
}

/**
 * 更新个人资料请求
 */
export interface UpdateProfileRequest {
  avatar?: string
  nickname?: string
  phoneNumber?: string
  gender?: number
  birthday?: string
  address?: string
  bio?: string
}

/**
 * 修改密码请求
 */
export interface ChangePasswordRequest {
  oldPassword: string
  newPassword: string
}
```

- [ ] **Step 2: 提交类型定义文件**

```bash
git add src/frontend/rbac-admin/src/types/profile.d.ts
git commit -m "feat: 添加个人资料类型定义"
```

---

### Task 2: 创建个人资料 API

**Files:**
- Create: `src/frontend/rbac-admin/src/api/profile.ts`

- [ ] **Step 1: 创建 profile.ts 文件**

```typescript
import request from './request'
import type { ApiResponse } from '@/types/api'
import type { UserProfileDto, UpdateProfileRequest, ChangePasswordRequest } from '@/types/profile'

export const profileApi = {
  /**
   * 获取个人资料
   */
  get(): Promise<ApiResponse<UserProfileDto>> {
    return request.get('/Profile')
  },

  /**
   * 更新个人资料
   */
  update(data: UpdateProfileRequest): Promise<ApiResponse<void>> {
    return request.put('/Profile', data)
  },

  /**
   * 修改密码
   */
  changePassword(data: ChangePasswordRequest): Promise<ApiResponse<void>> {
    return request.post('/Profile/password', data)
  }
}
```

- [ ] **Step 2: 提交 API 文件**

```bash
git add src/frontend/rbac-admin/src/api/profile.ts
git commit -m "feat: 添加个人资料 API"
```

---

### Task 3: 创建个人资料页面

**Files:**
- Create: `src/frontend/rbac-admin/src/views/profile/index.vue`

- [ ] **Step 1: 创建 profile/index.vue 文件**

```vue
<template>
  <div class="profile-page">
    <!-- 基本资料卡片 -->
    <a-card title="基本资料" :bordered="false" class="profile-card">
      <template #extra>
        <a-button v-if="!isEditing" type="link" @click="startEdit">编辑</a-button>
        <template v-else>
          <a-button type="link" @click="cancelEdit">取消</a-button>
        </template>
      </template>

      <a-form
        :model="profileForm"
        :label-col="{ span: 4 }"
        :wrapper-col="{ span: 16 }"
      >
        <!-- 头像 -->
        <a-form-item label="头像">
          <div class="avatar-wrapper">
            <a-avatar :size="80" :src="profileForm.avatar">
              <template #icon>
                <UserOutlined />
              </template>
            </a-avatar>
            <div v-if="isEditing" class="avatar-tip">
              <a-typography-text type="secondary">
                头像上传功能开发中
              </a-typography-text>
            </div>
          </div>
        </a-form-item>

        <!-- 用户名（只读） -->
        <a-form-item label="用户名">
          <span class="readonly-field">{{ profileForm.username }}</span>
        </a-form-item>

        <!-- 邮箱（只读） -->
        <a-form-item label="邮箱">
          <span class="readonly-field">{{ profileForm.email }}</span>
        </a-form-item>

        <!-- 昵称 -->
        <a-form-item label="昵称">
          <a-input
            v-if="isEditing"
            v-model:value="profileForm.nickname"
            placeholder="请输入昵称"
            :maxlength="50"
          />
          <span v-else class="readonly-field">{{ profileForm.nickname || '-' }}</span>
        </a-form-item>

        <!-- 电话 -->
        <a-form-item label="电话">
          <a-input
            v-if="isEditing"
            v-model:value="profileForm.phoneNumber"
            placeholder="请输入电话号码"
            :maxlength="20"
          />
          <span v-else class="readonly-field">{{ profileForm.phoneNumber || '-' }}</span>
        </a-form-item>

        <!-- 性别 -->
        <a-form-item label="性别">
          <a-select
            v-if="isEditing"
            v-model:value="profileForm.gender"
            placeholder="请选择性别"
            style="width: 100%"
          >
            <a-select-option :value="0">未知</a-select-option>
            <a-select-option :value="1">男</a-select-option>
            <a-select-option :value="2">女</a-select-option>
          </a-select>
          <span v-else class="readonly-field">{{ genderText }}</span>
        </a-form-item>

        <!-- 生日 -->
        <a-form-item label="生日">
          <a-date-picker
            v-if="isEditing"
            v-model:value="birthdayValue"
            placeholder="请选择生日"
            style="width: 100%"
            value-format="YYYY-MM-DD"
          />
          <span v-else class="readonly-field">{{ profileForm.birthday || '-' }}</span>
        </a-form-item>

        <!-- 地址 -->
        <a-form-item label="地址">
          <a-input
            v-if="isEditing"
            v-model:value="profileForm.address"
            placeholder="请输入地址"
            :maxlength="255"
          />
          <span v-else class="readonly-field">{{ profileForm.address || '-' }}</span>
        </a-form-item>

        <!-- 简介 -->
        <a-form-item label="简介">
          <a-textarea
            v-if="isEditing"
            v-model:value="profileForm.bio"
            placeholder="请输入个人简介"
            :rows="4"
            :maxlength="500"
            show-count
          />
          <span v-else class="readonly-field">{{ profileForm.bio || '-' }}</span>
        </a-form-item>

        <!-- 保存按钮 -->
        <a-form-item v-if="isEditing" :wrapper-col="{ offset: 4, span: 16 }">
          <a-space>
            <a-button type="primary" :loading="saveLoading" @click="handleSave">
              保存
            </a-button>
            <a-button @click="cancelEdit">取消</a-button>
          </a-space>
        </a-form-item>
      </a-form>
    </a-card>

    <!-- 安全设置卡片 -->
    <a-card title="安全设置" :bordered="false" class="profile-card">
      <a-form
        ref="passwordFormRef"
        :model="passwordForm"
        :rules="passwordRules"
        :label-col="{ span: 4 }"
        :wrapper-col="{ span: 16 }"
      >
        <!-- 旧密码 -->
        <a-form-item label="旧密码" name="oldPassword">
          <a-input-password
            v-model:value="passwordForm.oldPassword"
            placeholder="请输入旧密码"
          />
        </a-form-item>

        <!-- 新密码 -->
        <a-form-item label="新密码" name="newPassword">
          <a-input-password
            v-model:value="passwordForm.newPassword"
            placeholder="请输入新密码"
          />
        </a-form-item>

        <!-- 确认密码 -->
        <a-form-item label="确认密码" name="confirmPassword">
          <a-input-password
            v-model:value="passwordForm.confirmPassword"
            placeholder="请再次输入新密码"
          />
        </a-form-item>

        <!-- 修改按钮 -->
        <a-form-item :wrapper-col="{ offset: 4, span: 16 }">
          <a-button
            type="primary"
            :loading="passwordLoading"
            @click="handleChangePassword"
          >
            修改密码
          </a-button>
        </a-form-item>
      </a-form>
    </a-card>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { message } from 'ant-design-vue'
import { UserOutlined } from '@ant-design/icons-vue'
import type { FormInstance, Rule } from 'ant-design-vue/es/form'
import type { Dayjs } from 'dayjs'
import dayjs from 'dayjs'
import { profileApi } from '@/api/profile'
import type { UserProfileDto, UpdateProfileRequest, ChangePasswordRequest } from '@/types/profile'

// 加载状态
const loading = ref(false)
const saveLoading = ref(false)
const passwordLoading = ref(false)

// 编辑模式
const isEditing = ref(false)

// 个人资料表单
const profileForm = reactive({
  username: '',
  email: '',
  avatar: '',
  nickname: '',
  phoneNumber: '',
  gender: 0,
  birthday: '',
  address: '',
  bio: ''
})

// 原始资料备份（用于取消编辑）
const originalProfile = reactive({ ...profileForm })

// 生日值（用于日期选择器）
const birthdayValue = computed<Dayjs | undefined>({
  get: () => profileForm.birthday ? dayjs(profileForm.birthday) : undefined,
  set: (val) => { profileForm.birthday = val ? val.format('YYYY-MM-DD') : '' }
})

// 性别文本
const genderText = computed(() => {
  const genderMap: Record<number, string> = { 0: '未知', 1: '男', 2: '女' }
  return genderMap[profileForm.gender] || '未知'
})

// 密码表单
const passwordFormRef = ref<FormInstance>()
const passwordForm = reactive({
  oldPassword: '',
  newPassword: '',
  confirmPassword: ''
})

// 密码验证规则
const passwordRules: Record<string, Rule[]> = {
  oldPassword: [{ required: true, message: '请输入旧密码', trigger: 'blur' }],
  newPassword: [
    { required: true, message: '请输入新密码', trigger: 'blur' },
    { min: 6, message: '密码至少6位', trigger: 'blur' }
  ],
  confirmPassword: [
    { required: true, message: '请确认新密码', trigger: 'blur' },
    {
      validator: (_rule, value) => {
        if (value !== passwordForm.newPassword) {
          return Promise.reject('两次输入的密码不一致')
        }
        return Promise.resolve()
      },
      trigger: 'blur'
    }
  ]
}

// 获取个人资料
async function fetchProfile() {
  loading.value = true
  try {
    const res = await profileApi.get()
    if (res.success && res.data) {
      Object.assign(profileForm, res.data)
      Object.assign(originalProfile, res.data)
    }
  } finally {
    loading.value = false
  }
}

// 开始编辑
function startEdit() {
  isEditing.value = true
  Object.assign(originalProfile, profileForm)
}

// 取消编辑
function cancelEdit() {
  isEditing.value = false
  Object.assign(profileForm, originalProfile)
}

// 保存资料
async function handleSave() {
  saveLoading.value = true
  try {
    const data: UpdateProfileRequest = {
      nickname: profileForm.nickname || undefined,
      phoneNumber: profileForm.phoneNumber || undefined,
      gender: profileForm.gender,
      birthday: profileForm.birthday || undefined,
      address: profileForm.address || undefined,
      bio: profileForm.bio || undefined
    }
    const res = await profileApi.update(data)
    if (res.success) {
      message.success('资料更新成功')
      isEditing.value = false
      Object.assign(originalProfile, profileForm)
    }
  } finally {
    saveLoading.value = false
  }
}

// 修改密码
async function handleChangePassword() {
  try {
    await passwordFormRef.value?.validate()
    passwordLoading.value = true

    const data: ChangePasswordRequest = {
      oldPassword: passwordForm.oldPassword,
      newPassword: passwordForm.newPassword
    }
    const res = await profileApi.changePassword(data)
    if (res.success) {
      message.success('密码修改成功')
      passwordFormRef.value?.resetFields()
    }
  } finally {
    passwordLoading.value = false
  }
}

onMounted(() => {
  fetchProfile()
})
</script>

<style scoped>
.profile-page {
  padding: 24px;
}

.profile-card {
  margin-bottom: 24px;
}

.avatar-wrapper {
  display: flex;
  align-items: center;
  gap: 16px;
}

.avatar-tip {
  font-size: 12px;
}

.readonly-field {
  color: rgba(0, 0, 0, 0.85);
}
</style>
```

- [ ] **Step 2: 提交页面文件**

```bash
git add src/frontend/rbac-admin/src/views/profile/index.vue
git commit -m "feat: 添加个人资料页面"
```

---

### Task 4: 添加个人资料路由

**Files:**
- Modify: `src/frontend/rbac-admin/src/router/routes.ts`

- [ ] **Step 1: 修改 routes.ts 添加个人资料路由**

在 Layout 的 children 数组中添加 profile 路由：

```typescript
children: [
  {
    path: 'dashboard',
    name: 'Dashboard',
    component: () => import('@/views/dashboard/index.vue'),
    meta: { title: '首页', icon: 'home' }
  },
  {
    path: 'profile',
    name: 'Profile',
    component: () => import('@/views/profile/index.vue'),
    meta: { title: '个人资料', requiresAuth: true }
  }
]
```

完整文件内容：

```typescript
import type { RouteRecordRaw } from 'vue-router'

export const constantRoutes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'Login',
    component: () => import('@/views/login/index.vue'),
    meta: { title: '登录' }
  },
  {
    path: '/404',
    name: 'NotFound',
    component: () => import('@/views/error/404.vue'),
    meta: { title: '404' }
  }
]

export const asyncRoutes: RouteRecordRaw[] = [
  {
    path: '/',
    name: 'Layout',
    component: () => import('@/components/Layout/index.vue'),
    redirect: '/dashboard',
    children: [
      {
        path: 'dashboard',
        name: 'Dashboard',
        component: () => import('@/views/dashboard/index.vue'),
        meta: { title: '首页', icon: 'home' }
      },
      {
        path: 'profile',
        name: 'Profile',
        component: () => import('@/views/profile/index.vue'),
        meta: { title: '个人资料', requiresAuth: true }
      }
    ]
  },
  {
    path: '/system',
    name: 'System',
    component: () => import('@/components/Layout/index.vue'),
    redirect: '/system/menu',
    meta: { title: '系统管理', icon: 'setting' },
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
      }
    ]
  },
  {
    path: '/:pathMatch(.*)*',
    redirect: '/404'
  }
]
```

- [ ] **Step 2: 提交路由修改**

```bash
git add src/frontend/rbac-admin/src/router/routes.ts
git commit -m "feat: 添加个人资料路由"
```

---

### Task 5: 验证前端构建

- [ ] **Step 1: 安装依赖并构建**

```bash
cd src/frontend/rbac-admin && npm install && npm run build
```

预期：构建成功

- [ ] **Step 2: 确认最终提交**

```bash
git status
```

---

## 自检清单

- [x] Spec 覆盖：每个需求都有对应任务
- [x] 无占位符：所有代码都是完整的
- [x] 类型一致性：前端类型与后端 DTO 一致
