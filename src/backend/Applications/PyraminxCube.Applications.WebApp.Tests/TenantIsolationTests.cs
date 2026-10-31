using System.Net;
using Xunit;

namespace PyraminxCube.Applications.WebApp.Tests;

/// <summary>
/// 租户隔离集成测试：
/// 已认证请求的租户一律以令牌 tenant_id claim 为准，携带不一致的 X-Tenant-Id 请求头返回 403；
/// 匿名登录仍允许通过 X-Tenant-Id 选择租户（认证前唯一可用的租户指定方式）。
/// </summary>
public class TenantIsolationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    /// <summary>
    /// 初始化租户隔离测试
    /// </summary>
    /// <param name="factory">测试宿主工厂</param>
    public TenantIsolationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// 已认证用户（令牌租户 1）携带 X-Tenant-Id: 999 读取角色列表：返回 403，不得读取租户 999 数据
    /// </summary>
    [Fact]
    public async Task GetRoles_WithMismatchedTenantHeader_ReturnsForbidden()
    {
        using var client = _factory.CreateClient();
        var accessToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        var response = await client.GetAsync("/api/Roles", accessToken, tenantIdHeader: "999");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// 已认证用户携带与令牌一致的 X-Tenant-Id: 1：正常返回 200（一致的请求头不构成跨租户越权）
    /// </summary>
    [Fact]
    public async Task GetRoles_WithTenantHeaderMatchingToken_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        var accessToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        var response = await client.GetAsync("/api/Roles", accessToken, tenantIdHeader: "1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// 匿名登录携带 X-Tenant-Id: 999（种子数据中不存在该租户用户）：返回 401。
    /// 匿名端点保留请求头选择租户的能力，但凭证仍必须在该租户内校验通过。
    /// </summary>
    [Fact]
    public async Task Login_WithUnknownTenantHeader_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostJsonAsync(
            "/api/auth/login",
            new { username = ApiTestHelper.AdminUsername, password = ApiTestHelper.AdminPassword },
            tenantIdHeader: "999");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// 已认证用户（令牌租户 1）携带 X-Tenant-Id: 999 创建用户：返回 403，不得写入租户 999 数据
    /// </summary>
    [Fact]
    public async Task CreateUser_WithMismatchedTenantHeader_ReturnsForbidden()
    {
        using var client = _factory.CreateClient();
        var accessToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        var response = await client.PostJsonAsync(
            "/api/Users",
            new { username = "cross_tenant_user", email = "cross@test.local", password = "Cross@123456" },
            accessToken,
            tenantIdHeader: "999");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
