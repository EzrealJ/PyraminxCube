using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PyraminxCube.Applications.WebApp.Auth;
using PyraminxCube.Rbac.Core.Abstractions;
using PyraminxCube.Rbac.Core.Services;
using PyraminxCube.Web.Abstractions;
using PyraminxCube.Web.AspNetCore.Auth;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// 认证控制器（登录、令牌刷新、当前用户信息）
/// </summary>
public class AuthController : BaseController
{
    private readonly IUserService _userService;
    private readonly IPermissionService _permissionService;
    private readonly JwtTokenService _jwtTokenService;
    private readonly ICurrentUser _currentUser;
    private readonly JwtOptions _jwtOptions;

    public AuthController(
        IUserService userService,
        IPermissionService permissionService,
        JwtTokenService jwtTokenService,
        ICurrentUser currentUser,
        IOptions<JwtOptions> jwtOptions)
    {
        _userService = userService;
        _permissionService = permissionService;
        _jwtTokenService = jwtTokenService;
        _currentUser = currentUser;
        _jwtOptions = jwtOptions.Value;
    }

    /// <summary>
    /// 用户登录
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _userService.AuthenticateAsync(CurrentTenantId, request.Username, request.Password);

        if (result == null)
        {
            return Unauthorized(ApiResponse.Fail("用户名或密码错误"));
        }

        var tokenPair = _jwtTokenService.IssueTokens(
            result.UserId,
            CurrentTenantId,
            result.Username,
            result.IsSuperAdmin,
            result.RoleIds);

        return Success(new LoginResponse
        {
            AccessToken = tokenPair.AccessToken,
            RefreshToken = tokenPair.RefreshToken,
            ExpiresInSeconds = tokenPair.ExpiresInSeconds,
            UserId = result.UserId,
            Username = result.Username,
            Nickname = result.Nickname,
            IsSuperAdmin = result.IsSuperAdmin,
            RoleIds = result.RoleIds
        }, "登录成功");
    }

    /// <summary>
    /// 刷新访问令牌
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        var handler = new JwtSecurityTokenHandler();

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = _jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Secret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // 验证刷新令牌（签名 / 有效期 / 格式）
        ClaimsPrincipal principal;
        try
        {
            principal = handler.ValidateToken(request.RefreshToken, validationParameters, out _);
        }
        catch (ArgumentException)
        {
            return Unauthorized(ApiResponse.Fail("刷新令牌无效"));
        }
        catch (SecurityTokenException)
        {
            return Unauthorized(ApiResponse.Fail("刷新令牌无效"));
        }

        // 必须是 refresh 类型令牌（access 令牌不能用于刷新）
        if (principal.FindFirst(JwtClaimNames.TokenType)?.Value != JwtTokenTypes.Refresh)
        {
            return Unauthorized(ApiResponse.Fail("刷新令牌无效"));
        }

        var userIdClaim = principal.FindFirst(JwtClaimNames.UserId)?.Value;
        var tenantIdClaim = principal.FindFirst(JwtClaimNames.TenantId)?.Value;

        if (userIdClaim == null || tenantIdClaim == null
            || !long.TryParse(userIdClaim, out var userId)
            || !long.TryParse(tenantIdClaim, out var tenantId))
        {
            return Unauthorized(ApiResponse.Fail("刷新令牌无效"));
        }

        // 查库校验：用户必须存在且处于启用状态，角色与超管标记以数据库当前值为准。
        // 被禁用/被删除/角色被收回的用户立即无法续期，不再无限滚动刷新。
        var user = await _userService.GetActiveUserAsync(tenantId, userId);
        if (user == null)
        {
            return Unauthorized(ApiResponse.Fail("用户不存在或已被禁用，无法刷新令牌"));
        }

        var tokenPair = _jwtTokenService.IssueTokens(
            user.UserId,
            tenantId,
            user.Username,
            user.IsSuperAdmin,
            user.RoleIds);
        return Success(tokenPair);
    }

    /// <summary>
    /// 获取当前登录用户信息
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    public ActionResult Me()
    {
        return Success(new
        {
            _currentUser.UserId,
            _currentUser.UserName,
            _currentUser.TenantId,
            _currentUser.IsSuperAdmin,
            _currentUser.RoleIds
        });
    }

    /// <summary>
    /// 获取当前登录用户的权限与功能权限树
    /// </summary>
    [HttpGet("me/permissions")]
    [Authorize]
    public async Task<ActionResult> MyPermissions()
    {
        var userId = _currentUser.UserId!.Value;
        var tenantId = _currentUser.TenantId ?? 1;

        var permissions = await _permissionService.GetUserPermissionsAsync(userId, tenantId);
        var featureTree = await _permissionService.GetUserFeatureTreeAsync(userId, tenantId);

        return Success(new
        {
            Permissions = permissions,
            FeatureTree = featureTree
        });
    }
}
