# 用户个人资料管理功能实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 实现当前登录用户的个人资料管理功能，包括查看资料、修改资料和修改密码。

**Architecture:** 新增 `IProfileService` 接口和实现处理个人资料的查询与修改，在 `IAuthService` 中扩展添加修改密码功能。新建 `ProfileController` 提供 API 端点。

**Tech Stack:** ASP.NET Core, Entity Framework Core, xunit, FluentAssertions

---

## 文件结构

| 文件 | 操作 | 职责 |
|------|------|------|
| `src/backend/RBAC/PyraminxCube.Rbac.Core/Models/ProfileDtos.cs` | 创建 | 个人资料相关 DTO |
| `src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IProfileService.cs` | 创建 | 个人资料服务接口 |
| `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/ProfileService.cs` | 创建 | 个人资料服务实现 |
| `src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IAuthService.cs` | 修改 | 添加修改密码方法 |
| `src/backend/RBAC/PyraminxCube.Rbac.Core/Models/AuthDtos.cs` | 修改 | 添加 ChangePasswordRequest DTO |
| `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/AuthService.cs` | 修改 | 实现修改密码方法 |
| `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests/Services/ProfileServiceTests.cs` | 创建 | ProfileService 单元测试 |
| `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests/Services/AuthServiceTests.cs` | 创建 | AuthService 修改密码测试 |
| `src/backend/Applications/PyraminxCube.Applications.WebApp/Controllers/ProfileController.cs` | 创建 | 个人资料 API 控制器 |

---

### Task 1: 创建个人资料 DTO 模型

**Files:**
- Create: `src/backend/RBAC/PyraminxCube.Rbac.Core/Models/ProfileDtos.cs`

- [ ] **Step 1: 创建 ProfileDtos.cs 文件**

```csharp
namespace PyraminxCube.Rbac.Core.Models
{
    /// <summary>
    /// 用户资料
    /// </summary>
    public class UserProfileDto
    {
        /// <summary>
        /// 用户ID
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// 用户名
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// 邮箱
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// 头像URL
        /// </summary>
        public string? Avatar { get; set; }

        /// <summary>
        /// 昵称
        /// </summary>
        public string? Nickname { get; set; }

        /// <summary>
        /// 电话号码
        /// </summary>
        public string? PhoneNumber { get; set; }

        /// <summary>
        /// 性别：0-未知，1-男，2-女
        /// </summary>
        public int Gender { get; set; }

        /// <summary>
        /// 生日
        /// </summary>
        public DateOnly? Birthday { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// 个人简介
        /// </summary>
        public string? Bio { get; set; }
    }

    /// <summary>
    /// 更新个人资料请求
    /// </summary>
    public class UpdateProfileRequest
    {
        /// <summary>
        /// 头像URL
        /// </summary>
        public string? Avatar { get; set; }

        /// <summary>
        /// 昵称
        /// </summary>
        public string? Nickname { get; set; }

        /// <summary>
        /// 电话号码
        /// </summary>
        public string? PhoneNumber { get; set; }

        /// <summary>
        /// 性别：0-未知，1-男，2-女
        /// </summary>
        public int? Gender { get; set; }

        /// <summary>
        /// 生日
        /// </summary>
        public DateOnly? Birthday { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// 个人简介
        /// </summary>
        public string? Bio { get; set; }
    }

    /// <summary>
    /// 修改密码请求
    /// </summary>
    public class ChangePasswordRequest
    {
        /// <summary>
        /// 旧密码
        /// </summary>
        public string OldPassword { get; set; } = string.Empty;

        /// <summary>
        /// 新密码
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;
    }
}
```

- [ ] **Step 2: 提交 DTO 文件**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.Core/Models/ProfileDtos.cs
git commit -m "feat: 添加个人资料相关 DTO 模型"
```

---

### Task 2: 创建 IProfileService 接口

**Files:**
- Create: `src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IProfileService.cs`

- [ ] **Step 1: 创建 IProfileService.cs 文件**

```csharp
using PyraminxCube.Rbac.Core.Models;

namespace PyraminxCube.Rbac.Core.Services
{
    /// <summary>
    /// 个人资料服务接口
    /// 提供当前用户个人资料的查询和修改功能
    /// </summary>
    public interface IProfileService
    {
        /// <summary>
        /// 获取用户资料
        /// </summary>
        /// <param name="tenantId">租户ID</param>
        /// <param name="userId">用户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>用户资料</returns>
        Task<UserProfileDto> GetProfileAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 更新个人资料
        /// </summary>
        /// <param name="tenantId">租户ID</param>
        /// <param name="userId">用户ID</param>
        /// <param name="request">更新请求</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task UpdateProfileAsync(
            long tenantId,
            long userId,
            UpdateProfileRequest request,
            CancellationToken cancellationToken = default);
    }
}
```

- [ ] **Step 2: 提交接口文件**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IProfileService.cs
git commit -m "feat: 添加 IProfileService 接口"
```

---

### Task 3: 扩展 IAuthService 接口添加修改密码方法

**Files:**
- Modify: `src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IAuthService.cs`
- Modify: `src/backend/RBAC/PyraminxCube.Rbac.Core/Models/AuthDtos.cs`

- [ ] **Step 1: 在 IAuthService.cs 中添加修改密码方法**

在文件末尾 `}` 之前添加：

```csharp
        /// <summary>
        /// 修改密码
        /// </summary>
        /// <param name="tenantId">租户ID</param>
        /// <param name="userId">用户ID</param>
        /// <param name="request">修改密码请求</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task ChangePasswordAsync(
            long tenantId,
            long userId,
            ChangePasswordRequest request,
            CancellationToken cancellationToken = default);
```

完整文件内容：

```csharp
using PyraminxCube.Rbac.Core.Models;

namespace PyraminxCube.Rbac.Core.Services
{
    /// <summary>
    /// 认证服务接口
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// 用户登录
        /// </summary>
        /// <param name="request">登录请求</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>登录结果</returns>
        Task<LoginResult> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 获取用户菜单树
        /// </summary>
        /// <param name="tenantId">租户ID</param>
        /// <param name="userId">用户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>菜单树（仅模块和页面，不含按钮）</returns>
        Task<List<MenuTreeNode>> GetUserMenuTreeAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 根据用户ID获取用户信息
        /// </summary>
        /// <param name="tenantId">租户ID</param>
        /// <param name="userId">用户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>用户信息</returns>
        Task<UserInfo> GetUserInfoAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 验证密码
        /// </summary>
        /// <param name="username">用户名</param>
        /// <param name="password">密码</param>
        /// <param name="tenantId">租户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>验证成功返回用户ID，失败返回null</returns>
        Task<long?> ValidateCredentialsAsync(
            string username,
            string password,
            long tenantId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// 修改密码
        /// </summary>
        /// <param name="tenantId">租户ID</param>
        /// <param name="userId">用户ID</param>
        /// <param name="request">修改密码请求</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task ChangePasswordAsync(
            long tenantId,
            long userId,
            ChangePasswordRequest request,
            CancellationToken cancellationToken = default);
    }
}
```

- [ ] **Step 2: 提交接口修改**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.Core/Services/IAuthService.cs
git commit -m "feat: 在 IAuthService 中添加修改密码方法"
```

---

### Task 4: 编写 ProfileService 单元测试

**Files:**
- Create: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests/Services/ProfileServiceTests.cs`

- [ ] **Step 1: 编写 ProfileService 测试类**

```csharp
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;
using PyraminxCube.Rbac.EntityFrameworkCore.Services;
using Xunit;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Tests.Services;

/// <summary>
/// ProfileService 测试类
/// </summary>
public class ProfileServiceTests : TestBase
{
    private readonly ProfileService _profileService;

    public ProfileServiceTests()
    {
        _profileService = new ProfileService(DbContext);
    }

    #region GetProfileAsync 测试

    [Fact]
    public async Task GetProfileAsync_WithExistingUser_ReturnsProfile()
    {
        // Arrange
        var user = CreateTestUser(1, "testuser", "test@test.com", TestTenantId);
        DbContext.Users.Add(user);
        DbContext.UserProfiles.Add(new RbacUserProfile
        {
            UserId = 1,
            TenantId = TestTenantId,
            Nickname = "Test Nickname",
            PhoneNumber = "13800138000",
            Gender = 1,
            Bio = "Test bio",
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        });
        await DbContext.SaveChangesAsync();

        // Act
        var result = await _profileService.GetProfileAsync(TestTenantId, 1);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(1);
        result.Username.Should().Be("testuser");
        result.Email.Should().Be("test@test.com");
        result.Nickname.Should().Be("Test Nickname");
        result.PhoneNumber.Should().Be("13800138000");
        result.Gender.Should().Be(1);
        result.Bio.Should().Be("Test bio");
    }

    [Fact]
    public async Task GetProfileAsync_WithNonExistingUser_ThrowsException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _profileService.GetProfileAsync(TestTenantId, 999));
    }

    [Fact]
    public async Task GetProfileAsync_WithDifferentTenant_ThrowsException()
    {
        // Arrange
        DbContext.Users.Add(CreateTestUser(1, "user1", "user1@test.com", TestTenantId));
        await DbContext.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _profileService.GetProfileAsync(999L, 1));
    }

    [Fact]
    public async Task GetProfileAsync_WithoutProfile_ReturnsDefaultProfile()
    {
        // Arrange
        DbContext.Users.Add(CreateTestUser(1, "testuser", "test@test.com", TestTenantId));
        await DbContext.SaveChangesAsync();

        // Act
        var result = await _profileService.GetProfileAsync(TestTenantId, 1);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(1);
        result.Username.Should().Be("testuser");
        result.Nickname.Should().BeNull();
        result.PhoneNumber.Should().BeNull();
    }

    #endregion

    #region UpdateProfileAsync 测试

    [Fact]
    public async Task UpdateProfileAsync_WithValidData_UpdatesProfile()
    {
        // Arrange
        DbContext.Users.Add(CreateTestUser(1, "testuser", "test@test.com", TestTenantId));
        DbContext.UserProfiles.Add(new RbacUserProfile
        {
            UserId = 1,
            TenantId = TestTenantId,
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        });
        await DbContext.SaveChangesAsync();

        var request = new UpdateProfileRequest
        {
            Nickname = "New Nickname",
            PhoneNumber = "13900139000",
            Gender = 2,
            Bio = "New bio"
        };

        // Act
        await _profileService.UpdateProfileAsync(TestTenantId, 1, request);

        // Assert
        var profile = await DbContext.UserProfiles.FirstAsync(p => p.UserId == 1);
        profile.Nickname.Should().Be("New Nickname");
        profile.PhoneNumber.Should().Be("13900139000");
        profile.Gender.Should().Be(2);
        profile.Bio.Should().Be("New bio");
    }

    [Fact]
    public async Task UpdateProfileAsync_WithoutExistingProfile_CreatesProfile()
    {
        // Arrange
        DbContext.Users.Add(CreateTestUser(1, "testuser", "test@test.com", TestTenantId));
        await DbContext.SaveChangesAsync();

        var request = new UpdateProfileRequest
        {
            Nickname = "New Nickname",
            Bio = "New bio"
        };

        // Act
        await _profileService.UpdateProfileAsync(TestTenantId, 1, request);

        // Assert
        var profile = await DbContext.UserProfiles.FirstOrDefaultAsync(p => p.UserId == 1);
        profile.Should().NotBeNull();
        profile!.Nickname.Should().Be("New Nickname");
        profile.Bio.Should().Be("New bio");
    }

    [Fact]
    public async Task UpdateProfileAsync_WithNonExistingUser_ThrowsException()
    {
        // Arrange
        var request = new UpdateProfileRequest { Nickname = "Test" };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _profileService.UpdateProfileAsync(TestTenantId, 999, request));
    }

    [Fact]
    public async Task UpdateProfileAsync_WithPartialUpdate_OnlyUpdatesProvidedFields()
    {
        // Arrange
        DbContext.Users.Add(CreateTestUser(1, "testuser", "test@test.com", TestTenantId));
        DbContext.UserProfiles.Add(new RbacUserProfile
        {
            UserId = 1,
            TenantId = TestTenantId,
            Nickname = "Original Nickname",
            PhoneNumber = "13800138000",
            Gender = 1,
            Bio = "Original bio",
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        });
        await DbContext.SaveChangesAsync();

        var request = new UpdateProfileRequest
        {
            Nickname = "New Nickname"
            // 其他字段不设置
        };

        // Act
        await _profileService.UpdateProfileAsync(TestTenantId, 1, request);

        // Assert
        var profile = await DbContext.UserProfiles.FirstAsync(p => p.UserId == 1);
        profile.Nickname.Should().Be("New Nickname");
        profile.PhoneNumber.Should().Be("13800138000"); // 保持原值
        profile.Gender.Should().Be(1); // 保持原值
        profile.Bio.Should().Be("Original bio"); // 保持原值
    }

    #endregion
}
```

- [ ] **Step 2: 运行测试确认失败**

```bash
dotnet test src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests --filter "FullyQualifiedName~ProfileServiceTests"
```

预期：编译失败，ProfileService 类不存在

- [ ] **Step 3: 提交测试文件**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests/Services/ProfileServiceTests.cs
git commit -m "test: 添加 ProfileService 单元测试"
```

---

### Task 5: 实现 ProfileService

**Files:**
- Create: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/ProfileService.cs`

- [ ] **Step 1: 实现 ProfileService**

```csharp
using Microsoft.EntityFrameworkCore;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.Core.Services;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Services
{
    /// <summary>
    /// 个人资料服务实现
    /// </summary>
    public class ProfileService : IProfileService
    {
        private readonly RbacDbContext _dbContext;

        public ProfileService(RbacDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<UserProfileDto> GetProfileAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .Include(u => u.Profile)
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            return new UserProfileDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Avatar = user.Profile?.Avatar,
                Nickname = user.Profile?.Nickname,
                PhoneNumber = user.Profile?.PhoneNumber,
                Gender = user.Profile?.Gender ?? 0,
                Birthday = user.Profile?.Birthday,
                Address = user.Profile?.Address,
                Bio = user.Profile?.Bio
            };
        }

        public async Task UpdateProfileAsync(
            long tenantId,
            long userId,
            UpdateProfileRequest request,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            // 获取或创建用户扩展信息
            var profile = await _dbContext.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId && p.TenantId == tenantId, cancellationToken);

            if (profile == null)
            {
                profile = new RbacUserProfile
                {
                    TenantId = tenantId,
                    UserId = userId,
                    CreateTime = DateTimeOffset.UtcNow
                };
                _dbContext.UserProfiles.Add(profile);
            }

            // 更新提供的字段
            if (request.Avatar != null)
                profile.Avatar = request.Avatar;

            if (request.Nickname != null)
                profile.Nickname = request.Nickname;

            if (request.PhoneNumber != null)
                profile.PhoneNumber = request.PhoneNumber;

            if (request.Gender.HasValue)
                profile.Gender = request.Gender.Value;

            if (request.Birthday.HasValue)
                profile.Birthday = request.Birthday;

            if (request.Address != null)
                profile.Address = request.Address;

            if (request.Bio != null)
                profile.Bio = request.Bio;

            profile.ModifyTime = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
```

- [ ] **Step 2: 运行测试确认通过**

```bash
dotnet test src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests --filter "FullyQualifiedName~ProfileServiceTests"
```

预期：所有测试通过

- [ ] **Step 3: 提交实现文件**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/ProfileService.cs
git commit -m "feat: 实现 ProfileService 个人资料服务"
```

---

### Task 6: 编写 AuthService 修改密码测试

**Files:**
- Create: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests/Services/AuthServiceTests.cs`

- [ ] **Step 1: 编写修改密码测试**

```csharp
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;
using PyraminxCube.Rbac.EntityFrameworkCore.Services;
using Xunit;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Tests.Services;

/// <summary>
/// AuthService 测试类
/// </summary>
public class AuthServiceTests : TestBase
{
    private readonly AuthService _authService;
    private readonly JwtOptions _jwtOptions;

    public AuthServiceTests()
    {
        _jwtOptions = new JwtOptions
        {
            SecretKey = "ThisIsAVeryLongSecretKeyForTesting12345678",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            AccessTokenExpirationMinutes = 120
        };
        _authService = new AuthService(DbContext, Options.Create(_jwtOptions));
    }

    #region ChangePasswordAsync 测试

    [Fact]
    public async Task ChangePasswordAsync_WithValidOldPassword_UpdatesPassword()
    {
        // Arrange - 创建用户并设置已知密码
        var password = "oldPassword123";
        var hashedPassword = HashPasswordForTest(password);

        DbContext.Users.Add(new RbacUser
        {
            Id = 1,
            Username = "testuser",
            Email = "test@test.com",
            Password = hashedPassword,
            TenantId = TestTenantId,
            Status = 1,
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        });
        await DbContext.SaveChangesAsync();

        var request = new ChangePasswordRequest
        {
            OldPassword = "oldPassword123",
            NewPassword = "newPassword456"
        };

        // Act
        await _authService.ChangePasswordAsync(TestTenantId, 1, request);

        // Assert - 验证新密码可以验证通过
        var user = await DbContext.Users.FindAsync(1L);
        user.Should().NotBeNull();

        // 验证新密码
        var canLogin = await _authService.ValidateCredentialsAsync(
            "testuser", "newPassword456", TestTenantId);
        canLogin.Should().Be(1);
    }

    [Fact]
    public async Task ChangePasswordAsync_WithWrongOldPassword_ThrowsException()
    {
        // Arrange
        var hashedPassword = HashPasswordForTest("correctPassword");

        DbContext.Users.Add(new RbacUser
        {
            Id = 1,
            Username = "testuser",
            Email = "test@test.com",
            Password = hashedPassword,
            TenantId = TestTenantId,
            Status = 1,
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        });
        await DbContext.SaveChangesAsync();

        var request = new ChangePasswordRequest
        {
            OldPassword = "wrongPassword",
            NewPassword = "newPassword456"
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ChangePasswordAsync(TestTenantId, 1, request));
    }

    [Fact]
    public async Task ChangePasswordAsync_WithNonExistingUser_ThrowsException()
    {
        // Arrange
        var request = new ChangePasswordRequest
        {
            OldPassword = "oldPassword",
            NewPassword = "newPassword"
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ChangePasswordAsync(TestTenantId, 999, request));
    }

    [Fact]
    public async Task ChangePasswordAsync_WithDisabledUser_ThrowsException()
    {
        // Arrange
        var hashedPassword = HashPasswordForTest("oldPassword");

        DbContext.Users.Add(new RbacUser
        {
            Id = 1,
            Username = "testuser",
            Email = "test@test.com",
            Password = hashedPassword,
            TenantId = TestTenantId,
            Status = 0, // 禁用状态
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        });
        await DbContext.SaveChangesAsync();

        var request = new ChangePasswordRequest
        {
            OldPassword = "oldPassword",
            NewPassword = "newPassword"
        };

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.ChangePasswordAsync(TestTenantId, 1, request));
    }

    #endregion

    #region 辅助方法

    /// <summary>
    /// 为测试生成密码哈希（与 UserService.HashPassword 相同的算法）
    /// </summary>
    private static string HashPasswordForTest(string password)
    {
        using var deriveBytes = new System.Security.Cryptography.Rfc2898DeriveBytes(
            password, 16, 100000, System.Security.Cryptography.HashAlgorithmName.SHA256);
        byte[] salt = deriveBytes.Salt;
        byte[] hash = deriveBytes.GetBytes(32);

        byte[] hashBytes = new byte[48];
        Array.Copy(salt, 0, hashBytes, 0, 16);
        Array.Copy(hash, 0, hashBytes, 16, 32);

        return Convert.ToBase64String(hashBytes);
    }

    #endregion
}
```

- [ ] **Step 2: 运行测试确认失败**

```bash
dotnet test src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests --filter "FullyQualifiedName~AuthServiceTests"
```

预期：编译失败，ChangePasswordAsync 方法不存在

- [ ] **Step 3: 提交测试文件**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests/Services/AuthServiceTests.cs
git commit -m "test: 添加 AuthService 修改密码测试"
```

---

### Task 7: 实现 AuthService 修改密码方法

**Files:**
- Modify: `src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/AuthService.cs`

- [ ] **Step 1: 在 AuthService.cs 中添加修改密码方法**

在 `AuthService` 类的 `#region 私有方法` 之前添加：

```csharp
        public async Task ChangePasswordAsync(
            long tenantId,
            long userId,
            ChangePasswordRequest request,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            if (user.Status != 1)
            {
                throw new InvalidOperationException("用户已被禁用，无法修改密码");
            }

            // 验证旧密码
            if (!VerifyPassword(request.OldPassword, user.Password))
            {
                throw new InvalidOperationException("旧密码错误");
            }

            // 更新密码
            user.Password = HashPassword(request.NewPassword);
            user.ModifyTime = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
```

在 `#region 私有方法` 中添加密码哈希方法：

```csharp
        /// <summary>
        /// 使用 PBKDF2 加密密码
        /// </summary>
        private static string HashPassword(string password)
        {
            // 生成随机盐
            byte[] salt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);

            // 使用 PBKDF2 生成哈希
            var hash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
                System.Text.Encoding.UTF8.GetBytes(password),
                salt,
                100000,
                System.Security.Cryptography.HashAlgorithmName.SHA256,
                32);

            // 合并盐和哈希
            byte[] hashBytes = new byte[48];
            Array.Copy(salt, 0, hashBytes, 0, 16);
            Array.Copy(hash, 0, hashBytes, 16, 32);

            return Convert.ToBase64String(hashBytes);
        }
```

需要在文件顶部添加 using：

```csharp
using PyraminxCube.Rbac.Core.Models;
```

完整修改后的 AuthService.cs：

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.Core.Services;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Services
{
    /// <summary>
    /// JWT 配置选项
    /// </summary>
    public class JwtOptions
    {
        /// <summary>
        /// 密钥
        /// </summary>
        public string SecretKey { get; set; } = string.Empty;

        /// <summary>
        /// 签发者
        /// </summary>
        public string Issuer { get; set; } = string.Empty;

        /// <summary>
        /// 受众
        /// </summary>
        public string Audience { get; set; } = string.Empty;

        /// <summary>
        /// 访问令牌过期时间（分钟）
        /// </summary>
        public int AccessTokenExpirationMinutes { get; set; } = 120;

        /// <summary>
        /// 刷新令牌过期时间（天）
        /// </summary>
        public int RefreshTokenExpirationDays { get; set; } = 7;
    }

    /// <summary>
    /// 认证服务实现
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly RbacDbContext _dbContext;
        private readonly JwtOptions _jwtOptions;

        public AuthService(RbacDbContext dbContext, IOptions<JwtOptions> jwtOptions)
        {
            _dbContext = dbContext;
            _jwtOptions = jwtOptions.Value;
        }

        public async Task<LoginResult> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken = default)
        {
            var tenantId = request.TenantId ?? 1;

            // 验证用户凭证
            var userId = await ValidateCredentialsAsync(
                request.Username,
                request.Password,
                tenantId,
                cancellationToken);

            if (userId == null)
            {
                throw new UnauthorizedAccessException("用户名或密码错误");
            }

            // 获取用户信息
            var userInfo = await GetUserInfoAsync(tenantId, userId.Value, cancellationToken);

            // 生成 Token
            var accessToken = GenerateAccessToken(userInfo);
            var refreshToken = GenerateRefreshToken();
            var expiresIn = _jwtOptions.AccessTokenExpirationMinutes * 60;

            return new LoginResult
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresIn = expiresIn,
                User = userInfo
            };
        }

        public async Task<List<MenuTreeNode>> GetUserMenuTreeAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            // 获取用户角色
            var roleIds = await _dbContext.UserRoles
                .Where(ur => ur.UserId == userId && ur.TenantId == tenantId)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);

            if (roleIds.Count == 0)
            {
                return [];
            }

            // 获取用户有权限的功能ID
            var featureIds = await _dbContext.RoleFeaturePermissions
                .Where(rfp => roleIds.Contains(rfp.RoleId) && rfp.TenantId == tenantId)
                .Select(rfp => rfp.FeaturePermissionId)
                .Distinct()
                .ToListAsync(cancellationToken);

            // 获取功能详情（仅模块和页面，不含按钮）
            var features = await _dbContext.FeaturePermissions
                .Where(f => featureIds.Contains(f.Id)
                    && f.Status == 1
                    && !f.IsHidden
                    && (f.FeatureType == FeatureType.Module || f.FeatureType == FeatureType.Page))
                .OrderBy(f => f.SortOrder)
                .Select(f => new MenuTreeNode
                {
                    Id = f.Id,
                    FeatureCode = f.FeatureCode,
                    FeatureName = f.FeatureName,
                    Path = f.Path,
                    Icon = f.Icon,
                    Component = f.Component,
                    SortOrder = f.SortOrder,
                    FeatureType = f.FeatureType,
                    IsHidden = f.IsHidden
                })
                .ToListAsync(cancellationToken);

            // 获取 ParentCode 信息用于构建树
            var featureCodes = features.Select(f => f.FeatureCode).ToList();
            var parentInfo = await _dbContext.FeaturePermissions
                .Where(f => featureCodes.Contains(f.FeatureCode))
                .Select(f => new { f.FeatureCode, f.ParentCode })
                .ToListAsync(cancellationToken);

            var parentCodeDict = parentInfo.ToDictionary(f => f.FeatureCode, f => f.ParentCode);

            // 构建树形结构
            return BuildMenuTree(features, parentCodeDict);
        }

        public async Task<UserInfo> GetUserInfoAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .Include(u => u.Profile)
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            // 获取用户角色
            var roles = await _dbContext.UserRoles
                .Where(ur => ur.UserId == userId && ur.TenantId == tenantId)
                .Join(_dbContext.Roles,
                    ur => ur.RoleId,
                    r => r.Id,
                    (ur, r) => r.RoleName)
                .ToListAsync(cancellationToken);

            return new UserInfo
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Nickname = user.Profile?.Nickname,
                Avatar = user.Profile?.Avatar,
                IsSuperAdmin = user.IsSuperAdmin,
                Roles = roles,
                TenantId = tenantId
            };
        }

        public async Task<long?> ValidateCredentialsAsync(
            string username,
            string password,
            long tenantId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Username == username && u.TenantId == tenantId, cancellationToken);

            if (user == null || user.Status != 1)
            {
                return null;
            }

            if (!VerifyPassword(password, user.Password))
            {
                return null;
            }

            return user.Id;
        }

        public async Task ChangePasswordAsync(
            long tenantId,
            long userId,
            ChangePasswordRequest request,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            if (user.Status != 1)
            {
                throw new InvalidOperationException("用户已被禁用，无法修改密码");
            }

            // 验证旧密码
            if (!VerifyPassword(request.OldPassword, user.Password))
            {
                throw new InvalidOperationException("旧密码错误");
            }

            // 更新密码
            user.Password = HashPassword(request.NewPassword);
            user.ModifyTime = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        #region 私有方法

        private string GenerateAccessToken(UserInfo user)
        {
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Name, user.Username),
                new("tenant_id", user.TenantId.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            // 添加角色声明
            foreach (var role in user.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtOptions.Issuer,
                audience: _jwtOptions.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtOptions.AccessTokenExpirationMinutes),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string GenerateRefreshToken()
        {
            var randomBytes = RandomNumberGenerator.GetBytes(64);
            return Convert.ToBase64String(randomBytes);
        }

        /// <summary>
        /// 使用 PBKDF2 加密密码
        /// </summary>
        private static string HashPassword(string password)
        {
            // 生成随机盐
            byte[] salt = RandomNumberGenerator.GetBytes(16);

            // 使用 PBKDF2 生成哈希
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                100000,
                HashAlgorithmName.SHA256,
                32);

            // 合并盐和哈希
            byte[] hashBytes = new byte[48];
            Array.Copy(salt, 0, hashBytes, 0, 16);
            Array.Copy(hash, 0, hashBytes, 16, 32);

            return Convert.ToBase64String(hashBytes);
        }

        private static bool VerifyPassword(string password, string storedHash)
        {
            byte[] hashBytes = Convert.FromBase64String(storedHash);

            byte[] salt = new byte[16];
            Array.Copy(hashBytes, 0, salt, 0, 16);

            var hash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                100000,
                HashAlgorithmName.SHA256,
                32);

            for (int i = 0; i < 32; i++)
            {
                if (hashBytes[i + 16] != hash[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static List<MenuTreeNode> BuildMenuTree(
            List<MenuTreeNode> features,
            Dictionary<string, string?> parentCodeDict)
        {
            var codeToNode = features.ToDictionary(f => f.FeatureCode);
            var rootNodes = new List<MenuTreeNode>();

            foreach (var feature in features)
            {
                if (!parentCodeDict.TryGetValue(feature.FeatureCode, out var parentCode) ||
                    string.IsNullOrEmpty(parentCode) ||
                    !codeToNode.ContainsKey(parentCode))
                {
                    rootNodes.Add(feature);
                }
                else
                {
                    var parent = codeToNode[parentCode];
                    parent.Children.Add(feature);
                }
            }

            return rootNodes.OrderBy(n => n.SortOrder).ToList();
        }

        #endregion
    }
}
```

- [ ] **Step 2: 运行测试确认通过**

```bash
dotnet test src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore.Tests --filter "FullyQualifiedName~AuthServiceTests"
```

预期：所有测试通过

- [ ] **Step 3: 提交修改**

```bash
git add src/backend/RBAC/PyraminxCube.Rbac.EntityFrameworkCore/Services/AuthService.cs
git commit -m "feat: 实现 AuthService 修改密码功能"
```

---

### Task 8: 创建 ProfileController

**Files:**
- Create: `src/backend/Applications/PyraminxCube.Applications.WebApp/Controllers/ProfileController.cs`

- [ ] **Step 1: 创建 ProfileController**

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PyraminxCube.Applications.WebApp.Common;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.Core.Services;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// 个人资料管理控制器
/// </summary>
[Authorize]
public class ProfileController : BaseController
{
    private readonly IProfileService _profileService;
    private readonly IAuthService _authService;

    public ProfileController(IProfileService profileService, IAuthService authService)
    {
        _profileService = profileService;
        _authService = authService;
    }

    /// <summary>
    /// 获取当前用户资料
    /// </summary>
    [HttpGet]
    public async Task<ActionResult> GetProfile()
    {
        var profile = await _profileService.GetProfileAsync(CurrentTenantId, CurrentUserId);
        return Success(profile);
    }

    /// <summary>
    /// 更新个人资料
    /// </summary>
    [HttpPut]
    public async Task<ActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        await _profileService.UpdateProfileAsync(CurrentTenantId, CurrentUserId, request);
        return Success("资料更新成功");
    }

    /// <summary>
    /// 修改密码
    /// </summary>
    [HttpPost("password")]
    public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        await _authService.ChangePasswordAsync(CurrentTenantId, CurrentUserId, request);
        return Success("密码修改成功");
    }
}
```

- [ ] **Step 2: 构建并验证编译**

```bash
dotnet build src/backend/Applications/PyraminxCube.Applications.WebApp
```

预期：编译成功

- [ ] **Step 3: 提交控制器文件**

```bash
git add src/backend/Applications/PyraminxCube.Applications.WebApp/Controllers/ProfileController.cs
git commit -m "feat: 添加 ProfileController 个人资料管理控制器"
```

---

### Task 9: 运行全部测试并完成

- [ ] **Step 1: 运行所有测试**

```bash
dotnet test
```

预期：所有测试通过

- [ ] **Step 2: 确认最终提交**

```bash
git status
```

确认所有更改已提交

---

## 自检清单

- [x] Spec 覆盖：每个需求都有对应任务
- [x] 无占位符：所有代码都是完整的
- [x] 类型一致性：DTO 和接口定义一致
