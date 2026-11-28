using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PyraminxCube.Web.Abstractions;

namespace PyraminxCube.Web.AspNetCore.Auth;

/// <summary>
/// JWT 令牌签发服务
/// 签发 access / refresh 两种令牌，claims 契约由 <see cref="JwtClaimNames"/> 定义，
/// 与解析端（如 RBAC 的 HttpContextCurrentUser）保持一致
/// </summary>
public class JwtTokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    /// <summary>
    /// 签发访问令牌与刷新令牌
    /// </summary>
    /// <param name="userId">用户ID</param>
    /// <param name="tenantId">租户ID</param>
    /// <param name="username">用户名</param>
    /// <param name="isSuperAdmin">是否为超级管理员</param>
    /// <param name="roleIds">角色ID列表</param>
    /// <returns>令牌对</returns>
    public TokenPair IssueTokens(long userId, long tenantId, string username, bool isSuperAdmin, IReadOnlyList<long> roleIds)
    {
        var accessToken = GenerateToken(
            userId,
            tenantId,
            username,
            isSuperAdmin,
            roleIds,
            JwtTokenTypes.Access,
            TimeSpan.FromMinutes(_options.AccessTokenExpiresMinutes));

        var refreshToken = GenerateToken(
            userId,
            tenantId,
            username,
            isSuperAdmin,
            roleIds,
            JwtTokenTypes.Refresh,
            TimeSpan.FromDays(_options.RefreshTokenExpiresDays));

        return new TokenPair
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresInSeconds = _options.AccessTokenExpiresMinutes * 60
        };
    }

    /// <summary>
    /// 生成单个 JWT 令牌（HMAC-SHA256 签名）
    /// </summary>
    private string GenerateToken(
        long userId,
        long tenantId,
        string username,
        bool isSuperAdmin,
        IReadOnlyList<long> roleIds,
        string tokenType,
        TimeSpan expiresIn)
    {
        var now = DateTimeOffset.UtcNow;

        var claims = new List<Claim>
        {
            new(JwtClaimNames.UserId, userId.ToString()),
            new(JwtClaimNames.TenantId, tenantId.ToString()),
            new(JwtClaimNames.Username, username),
            new(JwtClaimNames.IsSuperAdmin, isSuperAdmin ? "true" : "false"),
            new(JwtClaimNames.TokenType, tokenType)
        };

        // 无角色时省略 role_ids claim
        if (roleIds.Count > 0)
        {
            claims.Add(new Claim(JwtClaimNames.RoleIds, string.Join(",", roleIds)));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.Add(expiresIn).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
