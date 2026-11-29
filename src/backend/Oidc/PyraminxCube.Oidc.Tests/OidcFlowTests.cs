using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace PyraminxCube.Oidc.Tests;

/// <summary>
/// OIDC 提供方端点集成测试(client_credentials 全流程)
/// </summary>
public class OidcFlowTests(OidcTestFactory factory) : IClassFixture<OidcTestFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task 发现文档可访问且含端点声明()
    {
        // 调试:打印 OpenIddict 实际生效的 issuer
        var serverOptions = factory.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenIddict.Server.OpenIddictServerOptions>>();
        var issuer = serverOptions.Value.Issuer?.ToString() ?? "(null)";

        var response = await _client.GetAsync("/.well-known/openid-configuration");
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK,
            $"issuer={issuer}; status {(int)response.StatusCode}; body {body[..Math.Min(400, body.Length)]}");

        var doc = JsonSerializer.Deserialize<JsonElement>(body);
        Assert.True(doc.TryGetProperty("token_endpoint", out var tokenEndpoint));
        Assert.Contains("/connect/token", tokenEndpoint.GetString());
        Assert.True(doc.TryGetProperty("jwks_uri", out _));
    }

    [Fact]
    public async Task JWKS端点返回签名密钥()
    {
        var response = await _client.GetAsync("/.well-known/jwks");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var doc = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(doc.TryGetProperty("keys", out var keys));
        Assert.NotEmpty(keys.EnumerateArray());
    }

    [Fact]
    public async Task 客户端凭证流程可获取访问令牌并调userinfo()
    {
        // 1. token 端点:client_credentials
        var tokenResponse = await _client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = "demo-service",
                ["client_secret"] = "demo-service-secret"
            }));

        var tokenBody = await tokenResponse.Content.ReadAsStringAsync();
        Assert.True(tokenResponse.StatusCode == HttpStatusCode.OK,
            $"token status {(int)tokenResponse.StatusCode}; body {tokenBody[..Math.Min(400, tokenBody.Length)]}");
        var tokens = JsonSerializer.Deserialize<JsonElement>(tokenBody);
        Assert.True(tokens.TryGetProperty("access_token", out var accessToken));
        Assert.NotEmpty(accessToken.GetString()!);

        // 2. userinfo:携带访问令牌
        var request = new HttpRequestMessage(HttpMethod.Get, "/connect/userinfo");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken.GetString());
        var userinfo = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, userinfo.StatusCode);
        var claims = await userinfo.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("demo-service", claims.GetProperty("sub").GetString());
    }

    [Fact]
    public async Task 错误的客户端密钥被拒绝()
    {
        // OAuth 规范:invalid_client 用 401 表示
        var response = await _client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = "demo-service",
                ["client_secret"] = "wrong-secret"
            }));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
