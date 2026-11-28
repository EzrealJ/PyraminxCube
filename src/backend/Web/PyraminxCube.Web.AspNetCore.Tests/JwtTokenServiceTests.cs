using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PyraminxCube.Web.Abstractions;
using PyraminxCube.Web.AspNetCore.Auth;
using Xunit;

namespace PyraminxCube.Web.AspNetCore.Tests;

/// <summary>
/// JwtTokenService 签发往返测试
/// </summary>
public class JwtTokenServiceTests
{
    private const string TestSecret = "unit-test-secret-key-must-be-at-least-32-chars!!";
    private const string TestIssuer = "TestIssuer";
    private const string TestAudience = "TestAudience";

    private static JwtTokenService CreateService(
        int accessMinutes = 120,
        int refreshDays = 7)
        => new(Options.Create(new JwtOptions
        {
            Secret = TestSecret,
            Issuer = TestIssuer,
            Audience = TestAudience,
            AccessTokenExpiresMinutes = accessMinutes,
            RefreshTokenExpiresDays = refreshDays
        }));

    private static TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = TestIssuer,
        ValidateAudience = true,
        ValidAudience = TestAudience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecret)),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    };

    private static ClaimsPrincipal Validate(string token)
        => new JwtSecurityTokenHandler().ValidateToken(token, CreateValidationParameters(), out _);

    [Fact]
    public void 签发访问令牌_claims契约完整()
    {
        var service = CreateService();

        var pair = service.IssueTokens(userId: 1, tenantId: 2, username: "admin", isSuperAdmin: true, roleIds: [3, 5]);

        var principal = Validate(pair.AccessToken);

        Assert.Equal("1", principal.FindFirst(JwtClaimNames.UserId)?.Value);
        Assert.Equal("2", principal.FindFirst(JwtClaimNames.TenantId)?.Value);
        Assert.Equal("admin", principal.FindFirst(JwtClaimNames.Username)?.Value);
        Assert.Equal("true", principal.FindFirst(JwtClaimNames.IsSuperAdmin)?.Value);
        Assert.Equal(JwtTokenTypes.Access, principal.FindFirst(JwtClaimNames.TokenType)?.Value);
        Assert.Equal("3,5", principal.FindFirst(JwtClaimNames.RoleIds)?.Value);
    }

    [Fact]
    public void 刷新令牌标记为refresh类型()
    {
        var service = CreateService();

        var pair = service.IssueTokens(1, 1, "admin", false, [1]);

        Assert.Equal(JwtTokenTypes.Refresh, Validate(pair.RefreshToken).FindFirst(JwtClaimNames.TokenType)?.Value);
    }

    [Fact]
    public void 无角色时省略role_ids_claim()
    {
        var service = CreateService();

        var pair = service.IssueTokens(1, 1, "admin", false, []);

        Assert.Null(Validate(pair.AccessToken).FindFirst(JwtClaimNames.RoleIds));
    }

    [Fact]
    public void 过期时间按配置换算()
    {
        var service = CreateService(accessMinutes: 30);

        var pair = service.IssueTokens(1, 1, "admin", false, []);

        Assert.Equal(30 * 60, pair.ExpiresInSeconds);
    }

    [Fact]
    public void 篡改的令牌验证失败()
    {
        var service = CreateService();

        var pair = service.IssueTokens(1, 1, "admin", false, []);
        var tampered = pair.AccessToken[..^4] + "0000";

        // IdentityModel 8.x 对签名不匹配抛 SecurityTokenException 族（如 SignatureKeyNotFound）
        Assert.ThrowsAny<SecurityTokenException>(() => Validate(tampered));
    }
}
