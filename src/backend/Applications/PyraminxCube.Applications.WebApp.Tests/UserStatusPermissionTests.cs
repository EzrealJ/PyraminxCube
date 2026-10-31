using System.Net;
using System.Text.Json;
using Xunit;

namespace PyraminxCube.Applications.WebApp.Tests;

/// <summary>
/// 用户状态变更即时生效集成测试：
/// PATCH {id}/status 禁用用户后，该用户仍在有效期内的 access 令牌立即失去 API 权限
/// （状态变更即时失效权限缓存 + 授权链路按用户 Status 判定，无需等待缓存过期）。
/// </summary>
/// <remarks>
/// PermissionCache 的内存后备实现使用进程级静态字典（按 租户+代数+用户ID 作缓存键），
/// 且 xunit 默认在测试类之间并行执行。AuthorizationTests 与 PermissionCacheInvalidationTests
/// 的目标用户分别落在自增ID 2 与 4 上，这里先创建三个占位用户，使本类的目标用户落在 ID 5，避免跨类缓存键碰撞。
/// </remarks>
public class UserStatusPermissionTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    /// <summary>
    /// 初始化用户状态权限测试
    /// </summary>
    /// <param name="factory">测试宿主工厂</param>
    public UserStatusPermissionTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// 分配 user 角色的用户禁用前可访问 /api/Roles/all（rbac:roles:get-all）；
    /// 管理员 PATCH 禁用后，同一 access 令牌立即 403（旧令牌不得在缓存期内继续放行）
    /// </summary>
    [Fact]
    public async Task DisableUser_RevokesApiAccessImmediatelyWithoutCacheExpiry()
    {
        using var client = _factory.CreateClient();

        // 1. 管理员登录
        var adminToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        // 2. 占位用户：使目标用户落在与其他并行测试类不冲突的用户ID上（见类备注）
        await client.CreateUserAsync(adminToken, "status_filler_1", "Filler1@123456");
        await client.CreateUserAsync(adminToken, "status_filler_2", "Filler2@123456");
        await client.CreateUserAsync(adminToken, "status_filler_3", "Filler3@123456");

        // 3. 创建目标用户并分配 user 角色
        var userId = await client.CreateUserAsync(adminToken, "status_target_user", "Target@123456");
        var roleId = await GetUserRoleIdByCodeAsync(client, adminToken, "user");
        Assert.True(roleId.HasValue, "种子数据应包含 user 角色");

        var assignRoles = await client.PutJsonAsync(
            $"/api/Users/{userId}/roles",
            new { userId, roleIds = new[] { roleId.Value } },
            adminToken);
        Assert.Equal(HttpStatusCode.OK, assignRoles.StatusCode);

        // 4. 目标用户登录并访问 /api/Roles/all（user 角色含 rbac:roles:get-all）→ 200（权限进入缓存）
        var userToken = await client.LoginAsync("status_target_user", "Target@123456");
        var beforeDisable = await client.GetAsync("/api/Roles/all", userToken);
        Assert.Equal(HttpStatusCode.OK, beforeDisable.StatusCode);

        // 5. 管理员禁用目标用户
        var toggleStatus = await client.PatchJsonAsync($"/api/Users/{userId}/status", null, adminToken);
        Assert.Equal(HttpStatusCode.OK, toggleStatus.StatusCode);

        // 6. 同一 access 令牌（仍在有效期内）立即失去权限 → 403
        var afterDisable = await client.GetAsync("/api/Roles/all", userToken);
        Assert.Equal(HttpStatusCode.Forbidden, afterDisable.StatusCode);

        // 7. 重新启用后权限即时恢复 → 200（启用同样即时失效缓存）
        var reEnable = await client.PatchJsonAsync($"/api/Users/{userId}/status", null, adminToken);
        Assert.Equal(HttpStatusCode.OK, reEnable.StatusCode);

        var afterReEnable = await client.GetAsync("/api/Roles/all", userToken);
        Assert.Equal(HttpStatusCode.OK, afterReEnable.StatusCode);
    }

    /// <summary>
    /// 在 /api/Roles/all 返回的角色数组中按 RoleCode 查找角色ID
    /// </summary>
    /// <param name="client">HTTP 客户端</param>
    /// <param name="adminToken">管理员 accessToken</param>
    /// <param name="roleCode">角色编码</param>
    /// <returns>命中的角色ID；未找到时返回 null</returns>
    private static async Task<long?> GetUserRoleIdByCodeAsync(HttpClient client, string adminToken, string roleCode)
    {
        var rolesAll = await client.GetAsync("/api/Roles/all", adminToken);
        Assert.Equal(HttpStatusCode.OK, rolesAll.StatusCode);
        var envelope = await ApiTestHelper.ParseAsync(rolesAll);
        Assert.True(envelope.Data.HasValue, "/api/Roles/all 响应应包含 data");

        if (envelope.Data.Value.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var item in envelope.Data.Value.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object
                && item.TryGetProperty("roleCode", out var code)
                && code.GetString() == roleCode
                && item.TryGetProperty("id", out var id))
            {
                return id.GetInt64();
            }
        }

        return null;
    }
}
