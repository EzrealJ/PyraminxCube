# 用户个人资料管理功能设计

## 1. 功能概述

实现当前登录用户的个人资料管理功能，包括：
- 查看个人资料
- 修改个人资料（昵称、头像、电话、性别、生日、地址、简介）
- 修改密码（需验证旧密码）

## 2. 现有基础

- 已有 `RbacUser` 和 `RbacUserProfile` 实体
- 已有 `IUserService` 接口（管理员视角的用户管理）
- 已有 `IAuthService` 认证服务
- 已有 `BaseController` 提供 `CurrentUserId`、`CurrentTenantId`

## 3. 架构设计

### 3.1 服务划分

| 服务 | 职责 |
|------|------|
| `IProfileService` | 个人资料的查询与修改 |
| `IAuthService` | 扩展添加修改密码功能 |

**设计理由：**
1. 个人资料管理是用户自服务，与管理员操作用户是不同场景，职责分离更清晰
2. 密码修改本质是认证相关操作，放在 `IAuthService` 更合理
3. 密码修改需要验证旧密码，与登录验证逻辑相似，可复用验证逻辑

### 3.2 依赖关系

```
ProfileController
    ├── IProfileService (个人资料)
    └── IAuthService (密码修改)
```

## 4. 数据模型

### 4.1 DTO 定义

#### UserProfileDto - 用户资料返回
```csharp
public class UserProfileDto
{
    public long Id { get; set; }
    public string Username { get; set; }
    public string Email { get; set; }
    public string? Avatar { get; set; }
    public string? Nickname { get; set; }
    public string? PhoneNumber { get; set; }
    public int Gender { get; set; }
    public DateOnly? Birthday { get; set; }
    public string? Address { get; set; }
    public string? Bio { get; set; }
}
```

#### UpdateProfileRequest - 更新资料请求
```csharp
public class UpdateProfileRequest
{
    public string? Avatar { get; set; }
    public string? Nickname { get; set; }
    public string? PhoneNumber { get; set; }
    public int? Gender { get; set; }
    public DateOnly? Birthday { get; set; }
    public string? Address { get; set; }
    public string? Bio { get; set; }
}
```

#### ChangePasswordRequest - 修改密码请求
```csharp
public class ChangePasswordRequest
{
    public string OldPassword { get; set; }  // 旧密码
    public string NewPassword { get; set; }  // 新密码
}
```

## 5. 接口设计

### 5.1 IProfileService

```csharp
public interface IProfileService
{
    /// <summary>
    /// 获取用户资料
    /// </summary>
    Task<UserProfileDto> GetProfileAsync(
        long tenantId,
        long userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 更新个人资料
    /// </summary>
    Task UpdateProfileAsync(
        long tenantId,
        long userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);
}
```

### 5.2 IAuthService 扩展

```csharp
// 在 IAuthService 中添加
/// <summary>
/// 修改密码
/// </summary>
Task ChangePasswordAsync(
    long tenantId,
    long userId,
    ChangePasswordRequest request,
    CancellationToken cancellationToken = default);
```

## 6. API 端点

新建 `ProfileController`：

| 方法 | 路由 | 说明 | 权限 |
|------|------|------|------|
| GET | `/api/profile` | 获取当前用户资料 | 需登录 |
| PUT | `/api/profile` | 更新个人资料 | 需登录 |
| POST | `/api/profile/password` | 修改密码 | 需登录 |

## 7. 实现要点

### 7.1 密码验证
- 修改密码时必须验证旧密码是否正确
- 使用与注册相同的密码验证逻辑

### 7.2 密码加密
- 新密码使用与注册相同的加密方式（BCrypt）
- 密码强度要求：至少 6 位

### 7.3 数据校验
- 昵称：最大 50 字符
- 电话：最大 20 字符
- 地址：最大 255 字符
- 简介：最大 500 字符

### 7.4 安全考虑
- 修改密码成功后，可选择是否使其他 Token 失效（后续扩展）
- 操作记录审计日志

## 8. 测试要点

### 8.1 单元测试
- `ProfileService` 的查询和更新逻辑
- `AuthService.ChangePasswordAsync` 的密码验证和更新逻辑
- 边界情况：用户不存在、旧密码错误等

### 8.2 集成测试
- API 端点的完整流程测试
- 权限验证测试
