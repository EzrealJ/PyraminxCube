# 用户后台管理功能设计文档

> 本文档详细描述用户后台管理功能的设计方案，包括前端基础管理界面和后端审计日志功能。

---

## 1. 项目概述

### 1.1 目标

完善用户后台管理功能，提供友好的管理界面和完善的操作审计能力。

### 1.2 范围

**前端：基础管理界面**
- 用户列表页面（分页、筛选、排序）
- 创建/编辑用户表单
- 分配角色功能（穿梭框）
- 启用/禁用/删除用户
- 重置密码功能

**后端：审计日志功能**
- 操作日志表设计
- 审计日志服务实现
- 集成到用户管理操作
- 日志查询API

### 1.3 开发顺序

采用分阶段实现策略：
1. **阶段一**：前端基础管理界面开发
2. **阶段二**：后端审计日志功能开发

---

## 2. 技术架构

### 2.1 前端技术栈

| 技术 | 版本 | 用途 |
|------|------|------|
| Vue.js | 3.x | 前端框架 |
| TypeScript | 5.x | 类型安全 |
| Vite | 5.x | 构建工具 |
| Element Plus | 2.x | UI组件库 |
| Pinia | 2.x | 状态管理 |
| Vue Router | 4.x | 路由管理 |
| Axios | 1.x | HTTP客户端 |

### 2.2 后端技术栈

| 技术 | 版本 | 用途 |
|------|------|------|
| ASP.NET Core | 10.0 | Web API框架 |
| Entity Framework Core | 10.0 | ORM框架 |
| SQLite/PostgreSQL | - | 数据库 |

### 2.3 现有后端API

用户管理相关API已经完善：

| 方法 | 路径 | 说明 |
|------|------|------|
| GET | /api/users | 获取用户列表 |
| GET | /api/users/count | 获取用户数量 |
| POST | /api/users | 创建用户 |
| PUT | /api/users/{id} | 更新用户 |
| DELETE | /api/users/{id} | 删除用户 |
| PATCH | /api/users/{id}/status | 启用/禁用用户 |
| PATCH | /api/users/{id}/password/reset | 重置密码 |
| PUT | /api/users/{id}/roles | 分配角色 |
| GET | /api/users/{id}/roles | 获取用户角色 |
| GET | /api/users/{id}/permissions | 获取用户权限 |

---

## 3. 阶段一：前端基础管理界面

### 3.1 页面结构

```
用户管理模块
├── 用户列表页面 (/system/users)
│   ├── 筛选区域
│   │   ├── 用户名输入框
│   │   ├── 邮箱输入框
│   │   ├── 状态选择框
│   │   ├── 创建时间范围选择
│   │   └── 查询/重置按钮
│   ├── 操作区域
│   │   └── 新增用户按钮
│   ├── 用户表格
│   │   ├── 用户名
│   │   ├── 邮箱
│   │   ├── 昵称
│   │   ├── 状态（标签）
│   │   ├── 角色（标签列表）
│   │   ├── 创建时间
│   │   └── 操作列
│   └── 分页组件
│
├── 创建/编辑用户对话框
│   ├── 基本信息
│   │   ├── 用户名（必填，创建后不可修改）
│   │   ├── 邮箱（必填）
│   │   └── 密码（创建时必填，编辑时可选）
│   ├── 扩展信息
│   │   ├── 昵称
│   │   ├── 电话号码
│   │   ├── 性别
│   │   ├── 生日
│   │   ├── 地址
│   │   └── 个人简介
│   └── 角色分配（穿梭框）
│
├── 分配角色对话框
│   ├── 用户信息显示
│   └── 角色穿梭框
│
└── 重置密码对话框
    ├── 用户信息显示
    └── 新密码输入框
```

### 3.2 组件设计

#### 3.2.1 用户列表页面 (index.vue)

**功能**：
- 展示用户列表，支持分页和筛选
- 提供用户操作入口

**状态管理**：
```typescript
interface UserListState {
  users: UserListItem[];
  total: number;
  loading: boolean;
  queryParams: UserQueryParams;
}
```

**主要方法**：
- `fetchUsers()` - 获取用户列表
- `handleSearch()` - 处理搜索
- `handleReset()` - 重置搜索条件
- `handleCreate()` - 打开创建对话框
- `handleEdit(user)` - 打开编辑对话框
- `handleDelete(user)` - 删除用户
- `handleToggleStatus(user)` - 切换用户状态
- `handleAssignRoles(user)` - 打开角色分配对话框
- `handleResetPassword(user)` - 打开重置密码对话框

#### 3.2.2 用户表单组件 (UserForm.vue)

**Props**：
```typescript
interface UserFormProps {
  visible: boolean;
  userId?: number;  // 编辑时传入
}
```

**表单字段**：
```typescript
interface UserFormData {
  // 基本信息
  username: string;
  email: string;
  password?: string;
  isSuperAdmin: boolean;

  // 扩展信息
  nickname?: string;
  phoneNumber?: string;
  gender?: number;
  birthday?: string;
  address?: string;
  bio?: string;

  // 角色分配
  roleIds: number[];
}
```

**验证规则**：
- 用户名：必填，3-50字符，字母数字下划线
- 邮箱：必填，邮箱格式
- 密码：创建时必填，6-20字符
- 电话：可选，手机号格式

#### 3.2.3 角色分配组件 (RoleAssign.vue)

**Props**：
```typescript
interface RoleAssignProps {
  visible: boolean;
  userId: number;
}
```

**数据结构**：
```typescript
interface RoleTransferData {
  allRoles: Role[];
  assignedRoleIds: number[];
}
```

#### 3.2.4 重置密码组件 (ResetPassword.vue)

**Props**：
```typescript
interface ResetPasswordProps {
  visible: boolean;
  userId: number;
}
```

**表单字段**：
```typescript
interface ResetPasswordData {
  newPassword: string;
  confirmPassword: string;
}
```

### 3.3 API服务层

```typescript
// src/api/user.ts
export const userApi = {
  // 获取用户列表
  getList: (params: UserQueryParams) =>
    request.get<ApiResponse<UserListItem[]>>('/api/users', { params }),

  // 获取用户数量
  getCount: (params: Omit<UserQueryParams, 'pageIndex' | 'pageSize'>) =>
    request.get<ApiResponse<CountResponse>>('/api/users/count', { params }),

  // 创建用户
  create: (data: CreateUserRequest) =>
    request.post<ApiResponse<{ id: number }>>('/api/users', data),

  // 更新用户
  update: (id: number, data: UpdateUserRequest) =>
    request.put<ApiResponse<void>>(`/api/users/${id}`, data),

  // 删除用户
  delete: (id: number) =>
    request.delete<ApiResponse<void>>(`/api/users/${id}`),

  // 切换用户状态
  toggleStatus: (id: number) =>
    request.patch<ApiResponse<{ isEnabled: boolean }>>(`/api/users/${id}/status`),

  // 重置密码
  resetPassword: (id: number, data: ResetPasswordRequest) =>
    request.patch<ApiResponse<void>>(`/api/users/${id}/password/reset`, data),

  // 获取用户角色
  getRoles: (id: number) =>
    request.get<ApiResponse<{ roleIds: number[] }>>(`/api/users/${id}/roles`),

  // 分配角色
  assignRoles: (id: number, data: AssignRolesRequest) =>
    request.put<ApiResponse<void>>(`/api/users/${id}/roles`, data),
};
```

### 3.4 状态管理

```typescript
// src/stores/user.ts
export const useUserStore = defineStore('user', {
  state: () => ({
    users: [] as UserListItem[],
    total: 0,
    loading: false,
    queryParams: {
      username: '',
      email: '',
      status: undefined,
      createdTimeStart: undefined,
      createdTimeEnd: undefined,
      pageIndex: 1,
      pageSize: 20,
    } as UserQueryParams,
  }),

  actions: {
    async fetchUsers() {
      this.loading = true;
      try {
        const [listRes, countRes] = await Promise.all([
          userApi.getList(this.queryParams),
          userApi.getCount(this.queryParams),
        ]);
        this.users = listRes.data;
        this.total = countRes.data.count;
      } finally {
        this.loading = false;
      }
    },

    async createUser(data: CreateUserRequest) {
      await userApi.create(data);
      await this.fetchUsers();
    },

    async updateUser(id: number, data: UpdateUserRequest) {
      await userApi.update(id, data);
      await this.fetchUsers();
    },

    async deleteUser(id: number) {
      await userApi.delete(id);
      await this.fetchUsers();
    },

    async toggleStatus(id: number) {
      const res = await userApi.toggleStatus(id);
      await this.fetchUsers();
      return res.data.isEnabled;
    },
  },
});
```

### 3.5 路由配置

```typescript
// src/router/index.ts
{
  path: '/system/users',
  name: 'SystemUsers',
  component: () => import('@/views/system/users/index.vue'),
  meta: {
    title: '用户管理',
    icon: 'user',
    requiresAuth: true,
    permission: 'system:user',
  },
}
```

### 3.6 文件结构

```
src/frontend/src/
├── views/
│   └── system/
│       └── users/
│           ├── index.vue              # 用户列表页面
│           └── components/
│               ├── UserForm.vue       # 创建/编辑表单
│               ├── RoleAssign.vue     # 角色分配
│               └── ResetPassword.vue  # 重置密码
├── api/
│   └── user.ts                        # 用户API
├── stores/
│   └── user.ts                        # 用户状态管理
└── types/
    └── user.ts                        # 用户类型定义
```

---

## 4. 阶段二：后端审计日志

### 4.1 数据库设计

#### 4.1.1 操作日志表 (OperationLogs)

| 字段名 | 类型 | 说明 |
|--------|------|------|
| Id | BIGINT | 主键 |
| TenantId | BIGINT | 租户ID |
| UserId | BIGINT | 操作用户ID |
| Username | VARCHAR(50) | 操作用户名（冗余存储） |
| Module | VARCHAR(50) | 操作模块（USER/ROLE/PERMISSION） |
| Action | VARCHAR(50) | 操作类型（CREATE/UPDATE/DELETE等） |
| TargetType | VARCHAR(50) | 目标类型（USER） |
| TargetId | BIGINT | 目标ID |
| TargetName | VARCHAR(200) | 目标名称 |
| BeforeData | TEXT | 操作前数据（JSON） |
| AfterData | TEXT | 操作后数据（JSON） |
| IpAddress | VARCHAR(50) | 操作者IP地址 |
| UserAgent | VARCHAR(500) | 浏览器UA |
| CreateTime | DATETIME | 操作时间 |

**索引**：
- `IX_OperationLogs_TenantId` - 租户ID索引
- `IX_OperationLogs_UserId` - 用户ID索引
- `IX_OperationLogs_Module` - 模块索引
- `IX_OperationLogs_CreateTime` - 创建时间索引

### 4.2 实体设计

```csharp
// PyraminxCube.Rbac.EntityFrameworkCore/Entities/OperationLogEntities.cs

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
        /// 操作模块
        /// </summary>
        public string Module { get; set; } = string.Empty;

        /// <summary>
        /// 操作类型
        /// </summary>
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// 目标类型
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

### 4.3 模型设计

```csharp
// PyraminxCube.Rbac.Core/Models/OperationLogModels.cs

namespace PyraminxCube.Rbac.Core.Models
{
    /// <summary>
    /// 操作模块枚举
    /// </summary>
    public enum OperationModule
    {
        USER,
        ROLE,
        PERMISSION
    }

    /// <summary>
    /// 操作类型枚举
    /// </summary>
    public enum OperationAction
    {
        CREATE,
        UPDATE,
        DELETE,
        TOGGLE_STATUS,
        ASSIGN_ROLE,
        RESET_PASSWORD
    }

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

### 4.4 服务接口

```csharp
// PyraminxCube.Rbac.Core/Services/IOperationLogService.cs

namespace PyraminxCube.Rbac.Core.Services
{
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
}
```

### 4.5 服务实现

```csharp
// PyraminxCube.Rbac.EntityFrameworkCore/Services/OperationLogService.cs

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

        // ... 其他方法实现
    }
}
```

### 4.6 集成到用户管理

在 `UserService` 中集成审计日志：

```csharp
public class UserService : IUserService
{
    private readonly RbacDbContext _dbContext;
    private readonly IOperationLogService _logService;
    private readonly ICurrentUser _currentUser;

    public async Task<long> CreateAsync(
        long tenantId,
        CreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        // ... 创建用户逻辑

        // 记录审计日志
        await _logService.LogAsync(tenantId, new OperationLogEntry
        {
            UserId = _currentUser.UserId,
            Username = _currentUser.Username,
            Module = "USER",
            Action = "CREATE",
            TargetType = "USER",
            TargetId = user.Id,
            TargetName = user.Username,
            AfterData = JsonSerializer.Serialize(new { user.Username, user.Email }),
            IpAddress = _currentUser.IpAddress,
            UserAgent = _currentUser.UserAgent
        }, cancellationToken);

        return user.Id;
    }

    // 其他方法类似，在关键操作后记录日志
}
```

### 4.7 API 控制器

```csharp
// PyraminxCube.Applications.WebApp/Controllers/OperationLogsController.cs

[ApiController]
[Route("api/operation-logs")]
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
```

### 4.8 审计日志记录的操作

| 操作 | Module | Action | 记录内容 |
|------|--------|--------|----------|
| 创建用户 | USER | CREATE | 新用户信息 |
| 编辑用户 | USER | UPDATE | 前后数据对比 |
| 删除用户 | USER | DELETE | 被删除用户信息 |
| 启用/禁用用户 | USER | TOGGLE_STATUS | 状态变更前后 |
| 分配角色 | USER | ASSIGN_ROLE | 角色分配变化 |
| 重置密码 | USER | RESET_PASSWORD | 仅记录操作，不记录密码 |

### 4.9 文件结构

```
src/backend/RBAC/
├── PyraminxCube.Rbac.Core/
│   ├── Models/
│   │   └── OperationLogModels.cs
│   └── Services/
│       └── IOperationLogService.cs
├── PyraminxCube.Rbac.EntityFrameworkCore/
│   ├── Entities/
│   │   └── OperationLogEntities.cs
│   ├── Configurations/
│   │   └── OperationLogConfigurations.cs
│   └── Services/
│       └── OperationLogService.cs
└── PyraminxCube.Applications.WebApp/
    └── Controllers/
        └── OperationLogsController.cs
```

---

## 5. 测试策略

### 5.1 前端测试

**单元测试**：
- 组件渲染测试
- 表单验证测试
- API调用测试

**E2E测试**：
- 用户列表展示
- 创建用户流程
- 编辑用户流程
- 删除用户流程
- 角色分配流程

### 5.2 后端测试

**单元测试**：
- OperationLogService 测试
- 日志记录逻辑测试

**集成测试**：
- 审计日志API测试
- 用户操作审计集成测试

---

## 6. 开发计划

### 6.1 阶段一：前端基础管理界面（预计 3-5 天）

**Day 1-2：基础框架搭建**
- 前端项目初始化
- 路由配置
- API服务层开发
- 状态管理配置

**Day 3-4：页面开发**
- 用户列表页面
- 创建/编辑表单
- 角色分配功能
- 其他操作功能

**Day 5：测试与优化**
- 单元测试编写
- E2E测试编写
- 性能优化
- Bug修复

### 6.2 阶段二：后端审计日志（预计 2-3 天）

**Day 1：基础设施**
- 数据库表创建
- 实体和模型开发
- 服务接口和实现

**Day 2：集成与API**
- 集成到用户管理操作
- 审计日志API开发
- 单元测试

**Day 3：测试与集成**
- 集成测试
- 前端集成审计日志展示（可选）
- Bug修复

---

## 7. 风险与注意事项

### 7.1 技术风险

- **前端框架版本兼容性**：确保Vue 3、Element Plus版本兼容
- **API接口变更**：后端API可能需要调整以适应前端需求
- **审计日志性能**：大量日志记录可能影响性能，需考虑异步记录

### 7.2 业务风险

- **敏感数据处理**：密码等敏感信息不应记录到日志
- **权限控制**：确保只有授权用户可以查看审计日志

### 7.3 缓解措施

- 采用异步方式记录审计日志，避免影响主业务流程
- 对敏感字段进行脱敏处理
- 完善的权限控制机制

---

## 8. 成功标准

### 8.1 功能标准

- ✅ 用户列表页面正常展示，支持分页和筛选
- ✅ 创建用户功能正常，数据验证正确
- ✅ 编辑用户功能正常，数据更新正确
- ✅ 角色分配功能正常，穿梭框交互流畅
- ✅ 启用/禁用用户功能正常
- ✅ 删除用户功能正常，有确认提示
- ✅ 重置密码功能正常
- ✅ 审计日志正确记录所有关键操作
- ✅ 审计日志查询功能正常

### 8.2 质量标准

- ✅ 所有单元测试通过
- ✅ 所有集成测试通过
- ✅ 代码覆盖率 >= 80%
- ✅ 无严重Bug
- ✅ 性能符合预期

### 8.3 用户体验标准

- ✅ 页面加载快速（< 2秒）
- ✅ 操作响应及时（< 500ms）
- ✅ 错误提示清晰友好
- ✅ 界面美观，交互流畅

---

## 9. 后续扩展

### 9.1 功能扩展

- 用户导入导出功能
- 用户会话管理
- 登录日志
- 更丰富的审计日志分析

### 9.2 技术扩展

- 审计日志导出
- 审计日志统计图表
- 审计日志告警机制

---

## 10. 参考资料

- [RBAC 设计文档](./RBAC/RBAC_Design.md)
- [数据库设计](./RBAC/Database_Design.md)
- [功能设计](./RBAC/Functional_Design.md)
- [Vue 3 文档](https://vuejs.org/)
- [Element Plus 文档](https://element-plus.org/)
- [ASP.NET Core 文档](https://docs.microsoft.com/aspnet/core/)
