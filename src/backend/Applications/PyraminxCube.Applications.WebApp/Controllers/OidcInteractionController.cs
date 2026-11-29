using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using PyraminxCube.Applications.WebApp.Auth;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// OIDC 提供方交互端点：授权码发放（authorize）、令牌交换（token）、用户信息（userinfo）
/// 与 SPA 联合会话桥（内部 JWT → OP 会话 cookie）。
/// </summary>
[ApiController]
public class OidcInteractionController(
    IOptions<OidcOptions> oidcOptions,
    ILogger<OidcInteractionController> logger) : ControllerBase
{
    /// <summary>
    /// OP 会话认证方案名（自签名 cookie）
    /// </summary>
    public const string SessionScheme = "OidcSession";

    private OidcOptions Options => oidcOptions.Value;

    /// <summary>
    /// 授权端点：已登录（OP 会话）→ 发授权码；未登录 → 302 前端登录页带 returnUrl
    /// </summary>
    [HttpGet("~/connect/authorize")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Authorize()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("OIDC 授权请求缺失");

        // 客户端与回调地址校验：授权码流程要求 public/confidential 客户端且 redirect_uri 已注册（OpenIddict 校验在 SignIn 时进行）
        var session = await HttpContext.AuthenticateAsync(SessionScheme);
        if (session?.Principal == null)
        {
            // 未登录：回前端登录页，登录后带 returnUrl 重走 authorize
            var returnUrl = Request.Path + Request.QueryString;
            var loginUrl = $"{ResolveFrontendBaseUrl()}/login?returnUrl={Uri.EscapeDataString(returnUrl)}" +
                           "&oidc=1";
            return Redirect(loginUrl);
        }

        // 用会话身份构造授权主体，并附上 client 请求的 scope
        var principal = CreateAuthorizedPrincipal(session.Principal, request.GetScopes());

        // 签发授权码并回跳客户端 redirect_uri（由 OpenIddict 处理）
        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// 令牌端点：授权码/refresh_token/client_credentials 三种交换（OpenIddict 托管协议细节）
    /// </summary>
    [HttpPost("~/connect/token")]
    [Produces("application/json")]
    public async Task<IActionResult> Exchange()
    {
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("OIDC 令牌请求缺失");

        if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType())
        {
            // 授权码 / 刷新令牌：主体来自 OpenIddict 验证过的发放记录
            var authentication = await HttpContext.AuthenticateAsync(
                OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            if (authentication?.Principal == null)
            {
                return Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            }

            var principal = authentication.Principal;
            MarkDestinations(principal);
            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsClientCredentialsGrantType())
        {
            // 机密客户端的机器对机器身份：sub = client_id
            var identity = new ClaimsIdentity(
                authenticationType: TokenValidationParameters.DefaultAuthenticationType,
                nameType: Claims.Name,
                roleType: Claims.Role);
            identity.AddClaim(Claims.Subject, request.ClientId ?? string.Empty, Destinations.AccessToken);
            identity.AddClaim(Claims.Name, request.ClientId ?? string.Empty, Destinations.AccessToken);

            var principal = new ClaimsPrincipal(identity);
            principal.SetScopes(request.GetScopes());
            MarkDestinations(principal);

            return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        logger.LogWarning("不支持的 OIDC 授权类型：{GrantType}", request.GrantType);
        return Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// 用户信息端点：携带 access token 返回当前主体声明
    /// </summary>
    [Authorize(AuthenticationSchemes = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)]
    [HttpGet("~/connect/userinfo")]
    [Produces("application/json")]
    public IActionResult UserInfo()
    {
        return Ok(new
        {
            sub = User.FindFirst(Claims.Subject)?.Value,
            name = User.FindFirst(Claims.Name)?.Value,
            email = User.FindFirst(Claims.Email)?.Value
        });
    }

    /// <summary>
    /// SPA 联合会话桥：用内部 JWT（Bearer）验证身份后，签发 OP 会话 cookie，
    /// 前端随后重定向到 /connect/authorize 完成第三方授权
    /// </summary>
    [Authorize]
    [HttpPost("/api/oidc/session")]
    public async Task<IActionResult> CreateSession()
    {
        // [Authorize] 已通过内部 JWT 验证，User 即当前用户
        var identity = new ClaimsIdentity(
            authenticationType: SessionScheme,
            nameType: Claims.Name,
            roleType: Claims.Role);
        identity.AddClaim(Claims.Subject,
            User.FindFirst("sub")?.Value ?? User.FindFirst("user_id")?.Value ?? string.Empty);
        // 内部 JWT 的用户名 claim 名为 username
        identity.AddClaim(Claims.Name,
            User.FindFirst("username")?.Value ?? User.Identity?.Name ?? string.Empty);
        var email = User.FindFirst("email")?.Value;
        if (!string.IsNullOrEmpty(email))
        {
            identity.AddClaim(Claims.Email, email);
        }

        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(SessionScheme, principal, new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        });

        return Ok(new { success = true });
    }

    /// <summary>
    /// 用会话身份 + 请求 scope 构造授权主体
    /// </summary>
    private ClaimsPrincipal CreateAuthorizedPrincipal(ClaimsPrincipal session, IEnumerable<string> scopes)
    {
        var identity = new ClaimsIdentity(
            authenticationType: TokenValidationParameters.DefaultAuthenticationType,
            nameType: Claims.Name,
            roleType: Claims.Role);

        foreach (var claim in new[]
                 {
                     (Claims.Subject, session.FindFirst(Claims.Subject)?.Value),
                     (Claims.Name, session.FindFirst(Claims.Name)?.Value),
                     (Claims.Email, session.FindFirst(Claims.Email)?.Value)
                 })
        {
            if (!string.IsNullOrEmpty(claim.Item2))
            {
                identity.AddClaim(claim.Item1, claim.Item2);
            }
        }

        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes(scopes.Distinct());
        MarkDestinations(principal);
        return principal;
    }

    /// <summary>
    /// 为声明标注目的地（access_token / identity_token），OpenIddict 签发时按目的地裁剪
    /// </summary>
    private static void MarkDestinations(ClaimsPrincipal principal)
    {
        foreach (var claim in principal.Claims)
        {
            claim.SetDestinations(claim.Type == Claims.Name || claim.Type == Claims.Email
                ? [Destinations.AccessToken, Destinations.IdentityToken]
                : [Destinations.AccessToken]);
        }
    }

    private string ResolveFrontendBaseUrl()
    {
        // 简化：从 OIDC 前端回调地址推导（.../oidc/callback → ...）
        var callback = Options.FrontendCallbackUrl;
        if (string.IsNullOrEmpty(callback))
        {
            return $"{Request.Scheme}://{Request.Host}";
        }

        var index = callback.IndexOf("/oidc/", StringComparison.Ordinal);
        return index > 0 ? callback[..index] : callback;
    }

    /// <summary>
    /// Cookie 会话方案注册（由 Program 调用，集中在此保持交互逻辑内聚）
    /// </summary>
    public static void AddSessionScheme(IServiceCollection services)
    {
        services.AddAuthentication()
            .AddCookie(SessionScheme, options =>
            {
                options.Cookie.Name = "pyraminx.oidc.session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = true;
                // 未登录访问 authorize 时不走默认 302 到 /Account/Login（由 authorize 逻辑自控）
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
            });
    }
}
