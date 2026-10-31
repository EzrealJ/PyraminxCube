using System.Net;
using Xunit;

namespace PyraminxCube.Applications.WebApp.Tests;

/// <summary>
/// 授权集成测试：无令牌 401、超级管理员跳过权限校验 200、认证但无权限 403
/// </summary>
public class AuthorizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    /// <summary>
    /// 初始化授权测试
    /// </summary>
    /// <param name="factory">测试宿主工厂</param>
    public AuthorizationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// 未携带令牌访问管理端点：返回 401
    /// </summary>
    [Fact]
    public async Task GetUsers_WithoutToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/Users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// 超级管理员携带令牌访问需要 rbac:users:list 权限的端点：跳过权限校验，返回 200
    /// </summary>
    [Fact]
    public async Task GetUsers_WithSuperAdminToken_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        var accessToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        var response = await client.GetAsync("/api/Users", accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// 管理员创建无角色普通用户 user1 后，user1 认证访问 GET /api/Roles（需 rbac:roles:list）：返回 403
    /// </summary>
    [Fact]
    public async Task GetRoles_WithNormalUserWithoutPermission_ReturnsForbidden()
    {
        using var client = _factory.CreateClient();
        var adminToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        await client.CreateUserAsync(adminToken, "user1", "User1@123456");
        var userToken = await client.LoginAsync("user1", "User1@123456");

        var response = await client.GetAsync("/api/Roles", userToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
