# 菜单管理与前端管理后台设计

> 复用 FeaturePermission 实现菜单管理，搭建完整的前端管理后台

---

## 1. 概述

### 1.1 目标

- 复用现有 `FeaturePermission` 作为菜单数据源
- 增强实体字段以支持菜单特性
- 搭建完整的前端管理后台（Vue 3 + Ant Design Vue）

### 1.2 范围

| 模块 | 功能 |
|------|------|
| 后端认证 | JWT 登录认证，集成 RBAC 用户表 |
| 后端菜单 API | 获取当前用户菜单树 |
| 前端登录 | 用户名密码登录 |
| 前端布局 | 左侧菜单 + 顶部导航 + 内容区 |
| 菜单管理 | 树形展示、增删改、拖拽排序 |
| 用户管理 | 用户 CRUD、角色分配 |
| 角色管理 | 角色 CRUD、权限分配 |

---

## 2. 后端设计

### 2.1 实体字段增强

**修改 `RbacFeaturePermission` 实体**，添加以下字段：

```csharp
/// <summary>
/// 状态：0-禁用，1-启用
/// </summary>
public int Status { get; set; } = 1;

/// <summary>
/// 前端组件路径（如：system/user/index）
/// </summary>
public string? Component { get; set; }

/// <summary>
/// 是否隐藏（有权限但不显示在菜单中）
/// </summary>
public bool IsHidden { get; set; } = false;
```

### 2.2 数据库迁移

使用 EF Core 迁移添加新字段，现有数据默认值：
- `Status = 1`（启用）
- `IsHidden = false`（不隐藏）
- `Component = null`

### 2.3 认证服务

**新增 `IAuthService` 接口**：

```csharp
public interface IAuthService
{
    /// <summary>
    /// 用户登录，返回 JWT Token
    /// </summary>
    Task<LoginResult> LoginAsync(LoginRequest request);

    /// <summary>
    /// 获取当前用户的菜单树
    /// </summary>
    Task<List<MenuTreeNode>> GetCurrentUserMenuAsync(long tenantId, long userId);

    /// <summary>
    /// 刷新 Token
    /// </summary>
    Task<LoginResult> RefreshTokenAsync(string refreshToken);
}

public class LoginResult
{
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }
    public long ExpiresIn { get; set; }
    public UserInfo User { get; set; }
}

public class UserInfo
{
    public long Id { get; set; }
    public string Username { get; set; }
    public string? Email { get; set; }
    public List<string> Roles { get; set; }
}
```

### 2.4 新增 API

**AuthController**：

| 方法 | 路径 | 说明 |
|------|------|------|
| POST | /api/auth/login | 用户登录 |
| POST | /api/auth/refresh | 刷新 Token |
| GET | /api/auth/me | 获取当前用户信息 |
| GET | /api/auth/menus | 获取当前用户菜单树 |

**菜单树响应结构**：

```json
{
  "id": 1,
  "featureCode": "system",
  "featureName": "系统管理",
  "path": "/system",
  "icon": "setting",
  "component": "Layout",
  "sortOrder": 1,
  "children": [
    {
      "id": 2,
      "featureCode": "system:user",
      "featureName": "用户管理",
      "path": "/system/user",
      "icon": "user",
      "component": "system/user/index",
      "sortOrder": 1,
      "children": []
    }
  ]
}
```

### 2.5 JWT 配置

**appsettings.json**：

```json
{
  "Jwt": {
    "SecretKey": "your-secret-key-at-least-32-characters-long",
    "Issuer": "PyraminxCube",
    "Audience": "PyraminxCube",
    "AccessTokenExpirationMinutes": 120,
    "RefreshTokenExpirationDays": 7
  }
}
```

---

## 3. 前端设计

### 3.1 技术栈

| 技术 | 版本 | 用途 |
|------|------|------|
| Vue | 3.4+ | 前端框架 |
| TypeScript | 5.x | 类型支持 |
| Vite | 5.x | 构建工具 |
| Ant Design Vue | 4.x | UI 组件库 |
| Vue Router | 4.x | 路由管理 |
| Pinia | 2.x | 状态管理 |
| Axios | 1.x | HTTP 请求 |
| Vite Plugin Pages | - | 文件路由（可选）|

### 3.2 目录结构

```
src/frontend/rbac-admin/
├── public/
├── src/
│   ├── api/                    # API 接口
│   │   ├── auth.ts             # 认证接口
│   │   ├── menu.ts             # 菜单接口
│   │   ├── user.ts             # 用户接口
│   │   └── role.ts             # 角色接口
│   ├── assets/                 # 静态资源
│   │   └── styles/
│   ├── components/             # 公共组件
│   │   ├── Layout/
│   │   │   ├── index.vue       # 布局主组件
│   │   │   ├── Sidebar.vue     # 侧边栏菜单
│   │   │   └── Header.vue      # 顶部导航
│   │   └── Table/
│   ├── composables/            # 组合式函数
│   │   ├── useAuth.ts          # 认证逻辑
│   │   └── usePermission.ts    # 权限逻辑
│   ├── directives/             # 自定义指令
│   │   └── permission.ts       # v-permission 指令
│   ├── layouts/                # 布局模板
│   │   └── default.vue
│   ├── router/                 # 路由配置
│   │   ├── index.ts
│   │   └── routes.ts           # 静态路由
│   ├── stores/                 # Pinia 状态
│   │   ├── auth.ts             # 认证状态
│   │   ├── menu.ts             # 菜单状态
│   │   └── permission.ts       # 权限状态
│   ├── types/                  # TypeScript 类型
│   │   ├── api.d.ts
│   │   ├── menu.d.ts
│   │   └── user.d.ts
│   ├── utils/                  # 工具函数
│   │   ├── request.ts          # Axios 封装
│   │   ├── storage.ts          # 本地存储
│   │   └── tree.ts             # 树形工具
│   ├── views/                  # 页面视图
│   │   ├── login/
│   │   │   └── index.vue
│   │   ├── dashboard/
│   │   │   └── index.vue
│   │   ├── system/
│   │   │   ├── menu/
│   │   │   │   └── index.vue   # 菜单管理
│   │   │   ├── user/
│   │   │   │   └── index.vue   # 用户管理
│   │   │   └── role/
│   │   │       └── index.vue   # 角色管理
│   │   └── error/
│   │       └── 404.vue
│   ├── App.vue
│   ├── main.ts
│   └── env.d.ts
├── index.html
├── package.json
├── tsconfig.json
├── vite.config.ts
└── .env
```

### 3.3 核心功能设计

#### 3.3.1 登录流程

```
用户输入用户名密码
    ↓
调用 POST /api/auth/login
    ↓
成功：存储 Token，获取用户菜单，跳转首页
失败：显示错误提示
```

#### 3.3.2 动态菜单

1. 登录成功后调用 `GET /api/auth/menus`
2. 将菜单数据存入 Pinia store
3. 根据菜单数据动态生成路由
4. 侧边栏根据菜单数据渲染

#### 3.3.3 权限控制

**路由守卫**：
- 检查 Token 是否存在
- 检查用户是否有访问权限

**按钮权限**：
- 使用 `v-permission` 指令
- 或使用 `hasPermission()` 函数

```vue
<a-button v-permission="['system:user:add']">新增用户</a-button>
```

#### 3.3.4 菜单管理页面

**功能**：
- 树形表格展示菜单层级
- 新增/编辑/删除菜单节点
- 拖拽排序
- 状态切换（启用/禁用）

**页面布局**：
```
┌─────────────────────────────────────────────────────┐
│ 菜单管理                           [新增根菜单]      │
├─────────────────────────────────────────────────────┤
│ ┌─────────────────────────────────────────────────┐ │
│ │ 菜单名称  │ 类型 │ 路径     │ 状态 │ 操作       │ │
│ ├─────────────────────────────────────────────────┤ │
│ │ ▼ 系统管理│ 模块 │ /system  │ 启用 │ 编辑 删除  │ │
│ │   用户管理│ 页面 │ /system/user │ 启用 │ 编辑 删除 │ │
│ │   角色管理│ 页面 │ /system/role │ 启用 │ 编辑 删除 │ │
│ └─────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────┘
```

### 3.4 API 接口封装

**request.ts**：

```typescript
import axios from 'axios'
import { useAuthStore } from '@/stores/auth'
import { message } from 'ant-design-vue'

const request = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL,
  timeout: 10000
})

// 请求拦截：添加 Token
request.interceptors.request.use(config => {
  const authStore = useAuthStore()
  if (authStore.token) {
    config.headers.Authorization = `Bearer ${authStore.token}`
  }
  return config
})

// 响应拦截：处理错误
request.interceptors.response.use(
  response => response.data,
  error => {
    if (error.response?.status === 401) {
      // Token 过期，跳转登录
      const authStore = useAuthStore()
      authStore.logout()
    }
    return Promise.reject(error)
  }
)

export default request
```

---

## 4. 实现计划

### Phase 1: 后端基础（预计 4 小时）

1. 增强 FeaturePermission 实体字段
2. 创建数据库迁移
3. 实现 JWT 认证服务
4. 创建 AuthController
5. 添加获取用户菜单 API

### Phase 2: 前端搭建（预计 3 小时）

1. 初始化 Vue 3 + Vite 项目
2. 配置 Ant Design Vue
3. 配置路由和 Pinia
4. 实现登录页面
5. 实现布局框架（侧边栏 + 顶部）

### Phase 3: 菜单管理（预计 3 小时）

1. 实现菜单管理页面
2. 树形表格展示
3. 新增/编辑/删除功能
4. 拖拽排序

### Phase 4: 用户角色管理（预计 4 小时）

1. 用户管理页面
2. 角色管理页面
3. 权限分配功能

### Phase 5: 联调测试（预计 2 小时）

1. 前后端联调
2. 权限验证测试
3. 边界情况处理

---

## 5. 风险与约束

### 5.1 已知风险

| 风险 | 影响 | 缓解措施 |
|------|------|----------|
| JWT Secret 管理不当 | 安全隐患 | 使用环境变量，生产环境用强密钥 |
| 前端菜单数据缓存 | 权限变更不及时 | 提供刷新机制，关键操作后重新获取 |

### 5.2 技术约束

- 后端基于 .NET 8
- 前端需要现代浏览器支持（ES2020+）
- 暂不支持国际化

---

## 6. 后续扩展

以下功能不在本期范围，但架构上预留扩展点：

- [ ] 国际化支持
- [ ] 暗黑模式
- [ ] 操作日志审计
- [ ] 数据权限前端配置
- [ ] 第三方登录（OAuth）
