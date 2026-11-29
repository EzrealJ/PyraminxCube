using System.Security.Claims;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PyraminxCube.Applications.WebApp.Auth;
using PyraminxCube.Rbac.Core.Services;
using PyraminxCube.Web.Abstractions;
using PyraminxCube.Web.AspNetCore.Auth;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// OIDC 依赖方（RP）控制器：授权码 + PKCE 登录流程，回调后映射本地用户并签发内部 JWT
/// </summary>
[ApiController]
[Route("api/auth/oidc")]
public class OidcController(
    IOptions<OidcOptions> oidcOptions,
    IOptions<JwtOptions> jwtOptions,
    IExternalIdentityService externalIdentityService,
    IUserService userService,
    JwtTokenService jwtTokenService,
    ILogger<OidcController> logger) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// state/nonce/PKCE 暂存（challenge → callback 的同进程传递；单实例部署，5 分钟过期）
    /// </summary>
    private static readonly Dictionary<string, (string Nonce, string Verifier, string Redirect, DateTimeOffset Expires)>
        StateCache = new();

    private OidcOptions Options => oidcOptions.Value;

    /// <summary>
    /// OIDC 可用状态（前端登录按钮显隐）；未启用时 404
    /// </summary>
    [HttpGet("status")]
    public IActionResult Status()
    {
        if (!Options.Enabled)
        {
            return NotFound();
        }

        return Ok(new { enabled = true, displayName = Options.DisplayName, provider = Options.Provider });
    }

    /// <summary>
    /// 发起外部登录：302 至 IdP 授权端点（授权码 + PKCE）
    /// </summary>
    /// <param name="redirect">登录成功后的前端跳转路径（如 /ideas）</param>
    [HttpGet("challenge")]
    public async Task<IActionResult> Challenge([FromQuery] string? redirect)
    {
        if (!Options.Enabled)
        {
            return NotFound();
        }

        var discovery = await GetDiscoveryAsync();
        var state = Base64Url(RandomNumberGenerator.GetBytes(24));
        var nonce = Base64Url(RandomNumberGenerator.GetBytes(24));
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(48));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

        StateCache[$"s:{state}"] = (nonce, verifier, redirect ?? "/", DateTimeOffset.UtcNow.AddMinutes(5));
        PruneStateCache();

        var query = new List<string>
        {
            "response_type=code",
            $"client_id={Uri.EscapeDataString(Options.ClientId)}",
            $"redirect_uri={Uri.EscapeDataString(Options.RedirectUri)}",
            $"scope={Uri.EscapeDataString(Options.Scopes)}",
            $"state={Uri.EscapeDataString(state)}",
            $"nonce={Uri.EscapeDataString(nonce)}",
            $"code_challenge={challenge}",
            "code_challenge_method=S256"
        };

        return Redirect($"{discovery.AuthorizationEndpoint}?{string.Join('&', query)}");
    }

    /// <summary>
    /// IdP 回调：兑换令牌、验证 id_token、身份映射、签发内部 JWT 并 302 回前端
    /// </summary>
    [HttpGet("callback")]
    public async Task<IActionResult> Callback([FromQuery] string? code, [FromQuery] string? state)
    {
        if (!Options.Enabled)
        {
            return NotFound();
        }

        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(state)
            || !StateCache.TryGetValue($"s:{state}", out var cached))
        {
            return BadRequest(ApiResponse.Fail("OIDC 登录状态无效或已过期，请重新发起登录"));
        }
        StateCache.Remove($"s:{state}");

        var discovery = await GetDiscoveryAsync();

        // 1. 授权码兑换令牌
        using var httpClient = CreateHttpClient();
        var tokenResponse = await httpClient.PostAsync(
            discovery.TokenEndpoint,
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["code"] = code,
                ["redirect_uri"] = Options.RedirectUri,
                ["client_id"] = Options.ClientId,
                ["client_secret"] = Options.ClientSecret,
                ["code_verifier"] = cached.Verifier
            }));

        if (!tokenResponse.IsSuccessStatusCode)
        {
            var body = await tokenResponse.Content.ReadAsStringAsync();
            logger.LogWarning("OIDC 令牌兑换失败：{Status} {Body}", (int)tokenResponse.StatusCode,
                body[..Math.Min(300, body.Length)]);
            return BadRequest(ApiResponse.Fail("OIDC 令牌兑换失败"));
        }

        var tokens = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            await tokenResponse.Content.ReadAsStringAsync(), JsonOptions);
        var idToken = tokens?["id_token"].GetString();
        if (string.IsNullOrEmpty(idToken))
        {
            return BadRequest(ApiResponse.Fail("OIDC 响应缺少 id_token"));
        }

        // 2. 验证 id_token（签名 + iss/aud/exp + nonce）
        var principal = await ValidateIdTokenAsync(discovery, idToken, cached.Nonce);
        var subject = principal?.FindFirst("sub")?.Value;
        if (principal == null || string.IsNullOrEmpty(subject))
        {
            return BadRequest(ApiResponse.Fail("id_token 校验失败"));
        }

        var email = principal.FindFirst("email")?.Value;
        var name = principal.FindFirst("name")?.Value ?? principal.FindFirst("preferred_username")?.Value;

        // 3. 身份映射 / 自动建档
        var provision = await externalIdentityService.AutoProvisionAsync(
            Options.Provider, subject, email, name, tenantId: 1);

        // 4. 签发内部 JWT（复用现有用户与角色体系）
        var auth = await userService.GetActiveUserAsync(1, provision.UserId);
        if (auth == null)
        {
            return BadRequest(ApiResponse.Fail("用户已禁用，无法登录"));
        }

        var tokenPair = jwtTokenService.IssueTokens(auth.UserId, 1, auth.Username, auth.IsSuperAdmin, auth.RoleIds);
        _ = jwtOptions; // 签发参数由 JwtTokenService 的 Options 驱动，此处仅保持依赖可见性

        // 5. 回前端（fragment 携带令牌，避免进服务器/代理日志）
        var redirect = string.IsNullOrEmpty(cached.Redirect) ? "/" : cached.Redirect;
        var fragment = $"access_token={Uri.EscapeDataString(tokenPair.AccessToken)}" +
                       $"&refresh_token={Uri.EscapeDataString(tokenPair.RefreshToken)}" +
                       $"&redirect={Uri.EscapeDataString(redirect)}" +
                       $"&username={Uri.EscapeDataString(auth.Username)}";
        return Redirect($"{Options.FrontendCallbackUrl}#{fragment}");
    }

    private static string Base64Url(byte[] bytes)
        => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static void PruneStateCache()
    {
        var expired = StateCache.Where(kv => kv.Value.Expires < DateTimeOffset.UtcNow).Select(kv => kv.Key).ToList();
        foreach (var key in expired)
        {
            StateCache.Remove(key);
        }
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    private sealed record DiscoveryDocument(string AuthorizationEndpoint, string TokenEndpoint, string JwksUri);

    private DiscoveryDocument? _discoveryCache;
    private DateTimeOffset _discoveryExpires;

    private async Task<DiscoveryDocument> GetDiscoveryAsync()
    {
        if (_discoveryCache != null && _discoveryExpires > DateTimeOffset.UtcNow)
        {
            return _discoveryCache;
        }

        using var httpClient = CreateHttpClient();
        var url = $"{Options.Authority.TrimEnd('/')}/.well-known/openid-configuration";
        var doc = await httpClient.GetFromJsonAsync<JsonElement>(url);
        var discovery = new DiscoveryDocument(
            doc.GetProperty("authorization_endpoint").GetString()!,
            doc.GetProperty("token_endpoint").GetString()!,
            doc.GetProperty("jwks_uri").GetString()!);

        _discoveryCache = discovery;
        _discoveryExpires = DateTimeOffset.UtcNow.AddHours(1);
        return discovery;
    }

    private async Task<ClaimsPrincipal?> ValidateIdTokenAsync(DiscoveryDocument discovery, string idToken, string nonce)
    {
        try
        {
            using var httpClient = CreateHttpClient();
            var jwksJson = await httpClient.GetStringAsync(discovery.JwksUri);
            var jwks = new JsonWebKeySet(jwksJson);

            var parameters = new TokenValidationParameters
            {
                ValidIssuer = Options.Authority,
                ValidAudience = Options.ClientId,
                IssuerSigningKeys = jwks.Keys,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1)
            };

            // Microsoft.IdentityModel.JsonWebTokens 的验证处理器
            var handler = new JsonWebTokenHandler();
            var result = handler.ValidateTokenAsync(idToken, parameters).Result;

            if (!result.IsValid)
            {
                logger.LogWarning("id_token 验证失败：{Error}", result.Exception?.Message);
                return null;
            }

            var nonceClaim = result.Claims.TryGetValue("nonce", out var n) ? n?.ToString() : null;
            if (nonceClaim != nonce)
            {
                logger.LogWarning("OIDC nonce 校验失败");
                return null;
            }

            return new ClaimsPrincipal(result.ClaimsIdentity);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "id_token 验证异常");
            return null;
        }
    }
}
