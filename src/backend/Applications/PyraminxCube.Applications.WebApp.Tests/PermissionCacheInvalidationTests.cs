using System.Net;
using System.Text.Json;
using Xunit;

namespace PyraminxCube.Applications.WebApp.Tests;

/// <summary>
/// 权限缓存即时失效集成测试：
/// 分配用户角色、追加角色 API 权限后，受影响用户的下一次请求即按新权限判定（无需等待缓存过期）；
/// 最后验证手动刷新当前租户缓存接口。
/// </summary>
/// <remarks>
/// PermissionCache 的内存后备实现使用进程级静态字典（按 租户+代数+用户ID 作缓存键），
/// 而 xunit 默认在测试类之间并行执行。本类与 AuthorizationTests 的 user1 在各自独立的
/// SQLite 内存库中会生成相同的自增用户ID，为避免跨类缓存键碰撞，
/// 这里先创建两个占位用户，使真正的 user1 落在与其他测试类不冲突的用户ID上。
/// </remarks>
public class PermissionCacheInvalidationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    /// <summary>
    /// 初始化权限缓存失效测试
    /// </summary>
    /// <param name="factory">测试宿主工厂</param>
    public PermissionCacheInvalidationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// 完整场景（单用例内顺序执行）：
    /// 无角色 403 → 分配 user 角色后即时 200（/api/Roles/all）→ 给 user 角色追加 rbac:roles:list 后
    /// 即时 200（/api/Roles）→ 手动刷新租户缓存 200
    /// </summary>
    [Fact]
    public async Task AssignRolesAndRoleApiPermissions_TakeEffectImmediatelyWithoutCacheExpiry()
    {
        using var client = _factory.CreateClient();

        // 1. 管理员登录
        var adminToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        // 2. 占位用户：使 user1 的自增用户ID与其他并行测试类错开（见类备注）
        await client.CreateUserAsync(adminToken, "cache_filler_1", "Filler1@123456");
        await client.CreateUserAsync(adminToken, "cache_filler_2", "Filler2@123456");

        // 3. 创建无角色的普通用户 user1 并登录
        var userId = await client.CreateUserAsync(adminToken, "user1", "User1@123456");
        var userToken = await client.LoginAsync("user1", "User1@123456");

        // 4. 未分配任何角色：GET /api/Roles（需 rbac:roles:list）→ 403
        var beforeAssign = await client.GetAsync("/api/Roles", userToken);
        Assert.Equal(HttpStatusCode.Forbidden, beforeAssign.StatusCode);

        // 5. 通过 /api/Roles/all 按 RoleCode 查找 user 角色ID（不硬编码）
        var rolesAll = await client.GetAsync("/api/Roles/all", adminToken);
        Assert.Equal(HttpStatusCode.OK, rolesAll.StatusCode);
        var rolesEnvelope = await ApiTestHelper.ParseAsync(rolesAll);
        Assert.True(rolesEnvelope.Data.HasValue, "/api/Roles/all 响应应包含 data");
        var userRole = FindRoleByCode(rolesEnvelope.Data.Value, "user");
        Assert.True(userRole.HasValue, "种子数据应包含 user 角色");
        var userRoleId = userRole.Value.GetProperty("id").GetInt64();

        // 6. 给 user1 分配 user 角色 → 缓存即时失效 → GET /api/Roles/all（user 角色含 rbac:roles:get-all）→ 200
        var assignRoles = await client.PutJsonAsync(
            $"/api/Users/{userId}/roles",
            new { userId, roleIds = new[] { userRoleId } },
            adminToken);
        Assert.Equal(HttpStatusCode.OK, assignRoles.StatusCode);

        var afterAssignRoles = await client.GetAsync("/api/Roles/all", userToken);
        Assert.Equal(HttpStatusCode.OK, afterAssignRoles.StatusCode);

        // 7. user 角色尚无 rbac:roles:list → GET /api/Roles 仍应 403
        var beforePermissionGrant = await client.GetAsync("/api/Roles", userToken);
        Assert.Equal(HttpStatusCode.Forbidden, beforePermissionGrant.StatusCode);

        // 8. 从 /api/ApiPermissions 分页中找到 rbac:roles:list 的记录ID
        var apiPage = await client.GetAsync("/api/ApiPermissions?pageIndex=1&pageSize=50", adminToken);
        Assert.Equal(HttpStatusCode.OK, apiPage.StatusCode);
        var apiEnvelope = await ApiTestHelper.ParseAsync(apiPage);
        Assert.True(apiEnvelope.Data.HasValue, "/api/ApiPermissions 响应应包含 data");
        var rolesListPermissionId = FindApiPermissionId(apiEnvelope.Data.Value, "rbac:roles:list");
        Assert.True(rolesListPermissionId.HasValue, "API 权限目录应包含 rbac:roles:list");
        var permissionId = rolesListPermissionId.Value;

        // 9. AssignApiPermissionsRequest 为全量替换语义：先取 user 角色当前已分配的 API 权限ID，再追加新权限
        var currentApiPermissions = await client.GetAsync($"/api/Roles/{userRoleId}/api-permissions", adminToken);
        Assert.Equal(HttpStatusCode.OK, currentApiPermissions.StatusCode);
        var currentEnvelope = await ApiTestHelper.ParseAsync(currentApiPermissions);
        Assert.True(currentEnvelope.Data.HasValue, "角色 API 权限响应应包含 data");
        var currentIds = ExtractApiPermissionIds(currentEnvelope.Data.Value);
        Assert.NotEmpty(currentIds);

        var fullIds = currentIds.Append(permissionId).Distinct().ToList();
        Assert.Contains(permissionId, fullIds);

        var assignApiPermissions = await client.PutJsonAsync(
            $"/api/Roles/{userRoleId}/api-permissions",
            new { roleId = userRoleId, apiPermissionIds = fullIds },
            adminToken);
        Assert.Equal(HttpStatusCode.OK, assignApiPermissions.StatusCode);

        // 10. 角色权限变更即时生效：GET /api/Roles（rbac:roles:list）→ 200
        var afterPermissionGrant = await client.GetAsync("/api/Roles", userToken);
        Assert.Equal(HttpStatusCode.OK, afterPermissionGrant.StatusCode);

        // 11. 手动刷新当前租户的权限缓存
        var refresh = await client.PostJsonAsync("/api/PermissionCache/refresh", null, adminToken);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    /// <summary>
    /// 在 /api/Roles/all 返回的角色数组中按 RoleCode 查找角色
    /// </summary>
    /// <param name="data">响应 data（角色数组）</param>
    /// <param name="roleCode">角色编码</param>
    /// <returns>命中的角色节点；未找到时返回 null</returns>
    private static JsonElement? FindRoleByCode(JsonElement data, string roleCode)
    {
        if (data.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var item in data.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object
                && item.TryGetProperty("roleCode", out var code)
                && code.GetString() == roleCode)
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>
    /// 在 /api/ApiPermissions 分页响应中按 ApiCode 查找权限记录ID
    /// </summary>
    /// <param name="data">响应 data（分页对象或数组）</param>
    /// <param name="apiCode">API 权限编码</param>
    /// <returns>命中的权限记录ID；未找到时返回 null</returns>
    private static long? FindApiPermissionId(JsonElement data, string apiCode)
    {
        var items = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("items", out var pagedItems)
            ? pagedItems
            : data;

        if (items.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object
                && item.TryGetProperty("apiCode", out var code)
                && code.GetString() == apiCode
                && item.TryGetProperty("id", out var id))
            {
                return id.GetInt64();
            }
        }

        return null;
    }

    /// <summary>
    /// 从 GET /api/Roles/{id}/api-permissions 的响应中提取已分配的 API 权限ID列表
    /// </summary>
    /// <param name="data">响应 data（RoleApiPermissionInfo）</param>
    /// <returns>API 权限ID列表</returns>
    private static List<long> ExtractApiPermissionIds(JsonElement data)
    {
        if (data.ValueKind == JsonValueKind.Object
            && data.TryGetProperty("apiPermissionIds", out var ids)
            && ids.ValueKind == JsonValueKind.Array)
        {
            return ids.EnumerateArray().Select(item => item.GetInt64()).ToList();
        }

        return [];
    }
}
