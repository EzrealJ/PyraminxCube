using System.Net;
using System.Text.Json;
using Xunit;

namespace PyraminxCube.Applications.WebApp.Tests;

/// <summary>
/// 认证端点集成测试：登录、刷新令牌、当前用户权限
/// </summary>
public class AuthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    /// <summary>
    /// 初始化认证端点测试
    /// </summary>
    /// <param name="factory">测试宿主工厂</param>
    public AuthEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// 种子账号 admin 登录成功：返回 200 与完整令牌对，且 isSuperAdmin 为 true
    /// </summary>
    [Fact]
    public async Task Login_WithSeedAdmin_ReturnsTokenPairAndSuperAdminFlag()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostJsonAsync(
            "/api/auth/login",
            new { username = ApiTestHelper.AdminUsername, password = ApiTestHelper.AdminPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var envelope = await ApiTestHelper.ParseAsync(response);
        Assert.True(envelope.Success, $"登录应成功：{envelope.Message}");
        Assert.True(envelope.Data.HasValue, "登录响应应包含 data");

        var data = envelope.Data.Value;
        Assert.False(string.IsNullOrEmpty(data.GetProperty("accessToken").GetString()), "accessToken 不应为空");
        Assert.False(string.IsNullOrEmpty(data.GetProperty("refreshToken").GetString()), "refreshToken 不应为空");
        Assert.True(data.GetProperty("isSuperAdmin").GetBoolean(), "admin 应为超级管理员");
        Assert.Equal(ApiTestHelper.AdminUsername, data.GetProperty("username").GetString());
        Assert.True(data.GetProperty("expiresInSeconds").GetInt32() > 0, "expiresInSeconds 应大于 0");
    }

    /// <summary>
    /// 密码错误：返回 401
    /// </summary>
    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostJsonAsync(
            "/api/auth/login",
            new { username = ApiTestHelper.AdminUsername, password = "Wrong@123456" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// 使用有效 refreshToken 刷新：返回 200 与新的 accessToken
    /// </summary>
    [Fact]
    public async Task Refresh_WithValidRefreshToken_ReturnsNewAccessToken()
    {
        using var client = _factory.CreateClient();

        var login = await client.PostJsonAsync(
            "/api/auth/login",
            new { username = ApiTestHelper.AdminUsername, password = ApiTestHelper.AdminPassword });
        var loginEnvelope = await ApiTestHelper.ParseAsync(login);
        Assert.True(loginEnvelope.Data.HasValue, "登录响应应包含 data");

        var refreshToken = loginEnvelope.Data.Value.GetProperty("refreshToken").GetString();
        Assert.False(string.IsNullOrEmpty(refreshToken), "登录响应应包含 refreshToken");

        var response = await client.PostJsonAsync("/api/auth/refresh", new { refreshToken });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var envelope = await ApiTestHelper.ParseAsync(response);
        Assert.True(envelope.Success, $"刷新令牌应成功：{envelope.Message}");
        Assert.True(envelope.Data.HasValue, "刷新响应应包含 data");
        Assert.False(
            string.IsNullOrEmpty(envelope.Data.Value.GetProperty("accessToken").GetString()),
            "刷新后应返回新的 accessToken");
    }

    /// <summary>
    /// 使用无效刷新令牌：返回 401
    /// </summary>
    [Fact]
    public async Task Refresh_WithInvalidToken_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostJsonAsync("/api/auth/refresh", new { refreshToken = "not-a-valid-jwt" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// 用户被禁用后（PATCH {id}/status）使用其 refreshToken 刷新：返回 401。
    /// 刷新链路必须查库校验用户状态，被禁用用户不得续期。
    /// </summary>
    [Fact]
    public async Task Refresh_WithDisabledUser_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();
        var adminToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        var userId = await client.CreateUserAsync(adminToken, "refresh_disabled_user", "Disabled@123456");

        var login = await client.PostJsonAsync(
            "/api/auth/login",
            new { username = "refresh_disabled_user", password = "Disabled@123456" });
        var loginEnvelope = await ApiTestHelper.ParseAsync(login);
        Assert.True(loginEnvelope.Data.HasValue, "登录响应应包含 data");
        var refreshToken = loginEnvelope.Data.Value.GetProperty("refreshToken").GetString();
        Assert.False(string.IsNullOrEmpty(refreshToken), "登录响应应包含 refreshToken");

        // 管理员禁用该用户
        var toggleStatus = await client.PatchJsonAsync($"/api/Users/{userId}/status", null, adminToken);
        Assert.Equal(HttpStatusCode.OK, toggleStatus.StatusCode);

        // 被禁用用户的刷新令牌不再有效
        var response = await client.PostJsonAsync("/api/auth/refresh", new { refreshToken });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// 携带 Bearer 令牌获取当前用户权限：返回 200，且超级管理员的 apiPermissions 数量不少于种子目录的 10 条
    /// </summary>
    [Fact]
    public async Task MyPermissions_WithAdminToken_ReturnsFullApiPermissionCatalog()
    {
        using var client = _factory.CreateClient();
        var accessToken = await client.LoginAsync(ApiTestHelper.AdminUsername, ApiTestHelper.AdminPassword);

        var response = await client.GetAsync("/api/auth/me/permissions", accessToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var envelope = await ApiTestHelper.ParseAsync(response);
        Assert.True(envelope.Success, $"获取当前用户权限应成功：{envelope.Message}");
        Assert.True(envelope.Data.HasValue, "me/permissions 响应应包含 data");

        var apiPermissions = ApiTestHelper.ResolveApiPermissions(envelope.Data.Value);
        Assert.True(
            apiPermissions.ValueKind == JsonValueKind.Array,
            $"data 中应包含 apiPermissions 数组，实际响应：{envelope.Data.Value.GetRawText()}");
        Assert.True(
            apiPermissions.GetArrayLength() >= 10,
            $"超级管理员的 apiPermissions 数量应不少于 10，实际 {apiPermissions.GetArrayLength()}");
    }
}
