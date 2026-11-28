# 用户个人资料管理前端设计

## 1. 功能概述

实现用户个人资料管理功能的前端界面，包括：
- 查看个人资料
- 修改个人资料（昵称、头像、电话、性别、生日、地址、简介）
- 修改密码（需验证旧密码）

## 2. 现有基础

- Vue 3 + TypeScript + Ant Design Vue
- 已有 `auth.ts` store 管理用户状态
- 已有 `userApi` 用户管理 API
- 已有布局和路由系统

## 3. 文件结构

| 文件 | 操作 | 职责 |
|------|------|------|
| `src/frontend/rbac-admin/src/api/profile.ts` | 创建 | 个人资料 API |
| `src/frontend/rbac-admin/src/types/profile.d.ts` | 创建 | 个人资料类型定义 |
| `src/frontend/rbac-admin/src/views/profile/index.vue` | 创建 | 个人资料页面 |
| `src/frontend/rbac-admin/src/router/routes.ts` | 修改 | 添加个人资料路由 |

## 4. API 设计

### profile.ts

```typescript
export const profileApi = {
  // 获取个人资料
  get(): Promise<ApiResponse<UserProfileDto>>

  // 更新个人资料
  update(data: UpdateProfileRequest): Promise<ApiResponse<void>>

  // 修改密码
  changePassword(data: ChangePasswordRequest): Promise<ApiResponse<void>>
}
```

### 端点对应

| 前端方法 | 后端端点 |
|----------|----------|
| `profileApi.get()` | GET `/api/profile` |
| `profileApi.update(data)` | PUT `/api/profile` |
| `profileApi.changePassword(data)` | POST `/api/profile/password` |

## 5. 类型定义

### UserProfileDto

```typescript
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
```

### UpdateProfileRequest

```typescript
export interface UpdateProfileRequest {
  avatar?: string
  nickname?: string
  phoneNumber?: string
  gender?: number
  birthday?: string
  address?: string
  bio?: string
}
```

### ChangePasswordRequest

```typescript
export interface ChangePasswordRequest {
  oldPassword: string
  newPassword: string
}
```

## 6. 页面设计

### 布局结构

个人资料页面包含两个卡片：
1. **基本资料卡片** - 显示和编辑个人资料
2. **安全设置卡片** - 修改密码

### 交互设计

1. **编辑模式**：基本资料支持查看/编辑模式切换
2. **表单验证**：
   - 昵称：可选，最大 50 字符
   - 电话：可选，最大 20 字符
   - 密码修改：旧密码必填、新密码必填、确认密码需匹配
3. **头像上传**：预留头像上传区域（显示占位符，暂不实现上传）
4. **成功反馈**：操作成功后显示提示消息

### 页面元素

```
┌─────────────────────────────────────────┐
│ 个人资料                                 │
├─────────────────────────────────────────┤
│ ┌─────────────────────────────────────┐ │
│ │ 基本资料                    [编辑]  │ │
│ ├─────────────────────────────────────┤ │
│ │ 头像: [头像占位符]                  │ │
│ │ 用户名: admin (只读)                │ │
│ │ 邮箱: admin@test.com (只读)         │ │
│ │ 昵称: [输入框]                      │ │
│ │ 电话: [输入框]                      │ │
│ │ 性别: [下拉选择]                    │ │
│ │ 生日: [日期选择]                    │ │
│ │ 地址: [输入框]                      │ │
│ │ 简介: [文本域]                      │ │
│ │                     [保存] [取消]   │ │
│ └─────────────────────────────────────┘ │
│                                         │
│ ┌─────────────────────────────────────┐ │
│ │ 安全设置                            │ │
│ ├─────────────────────────────────────┤ │
│ │ 旧密码: [密码框]                    │ │
│ │ 新密码: [密码框]                    │ │
│ │ 确认密码: [密码框]                  │ │
│ │                     [修改密码]      │ │
│ └─────────────────────────────────────┘ │
└─────────────────────────────────────────┘
```

## 7. 路由配置

在 `routes.ts` 中添加个人资料路由，不需要权限检查（任何登录用户都可访问）：

```typescript
{
  path: '/profile',
  name: 'Profile',
  component: () => import('@/views/profile/index.vue'),
  meta: { title: '个人资料', requiresAuth: true }
}
```
