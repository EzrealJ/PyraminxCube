using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using PyraminxCube.Web.Abstractions;
using PyraminxCube.Web.AspNetCore.Auth;

namespace PyraminxCube.Web.AspNetCore.Extensions;

/// <summary>
/// JWT 认证服务注册扩展
/// </summary>
public static class JwtServiceCollectionExtensions
{
    /// <summary>
    /// 配置节路径（对应 appsettings.json 的 Authentication:Jwt）
    /// </summary>
    public const string JwtConfigurationSection = "Authentication:Jwt";

    /// <summary>
    /// 注册 JWT 认证闭环：JwtOptions 绑定、签名密钥启动校验、JwtBearer 配置（refresh 令牌不得当 access 使用）与令牌签发服务。
    /// 认证方案仍由宿主通过 <c>app.UseAuthentication()</c> 启用。
    /// </summary>
    /// <param name="services">服务集合</param>
    /// <param name="configuration">应用配置</param>
    /// <param name="environment">宿主环境（用于开发默认密钥校验）</param>
    /// <returns>服务集合</returns>
    public static IServiceCollection AddWebJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var jwtSection = configuration.GetSection(JwtConfigurationSection);
        services.Configure<JwtOptions>(jwtSection);

        var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
        EnsureValidSecret(jwtOptions, environment);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                // refresh 令牌不得当 access 令牌使用
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var tokenType = context.Principal?.FindFirst(JwtClaimNames.TokenType)?.Value;
                        if (tokenType != JwtTokenTypes.Access)
                        {
                            context.Fail("invalid token type");
                        }
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddSingleton<JwtTokenService>();

        return services;
    }

    /// <summary>
    /// 校验 JWT 签名密钥配置：任何环境下缺失或长度不足 32 字符（HS256 安全要求）都拒绝启动；
    /// 非开发环境额外拒绝沿用开发默认密钥（该值已随仓库公开，任何人都可伪造令牌）。
    /// </summary>
    internal static void EnsureValidSecret(JwtOptions options, IWebHostEnvironment environment)
    {
        // 与 appsettings.Development.json 中的开发默认密钥保持一致（仅用于拒绝生产沿用，不是可用密钥）
        const string developmentDefaultSecret = "PyraminxCube-Dev-Secret-Key-Must-Be-At-Least-32-Chars!";

        if (string.IsNullOrWhiteSpace(options.Secret) || options.Secret.Trim().Length < 32)
        {
            throw new InvalidOperationException(
                "Authentication:Jwt:Secret 未配置或长度不足 32 字符，拒绝启动。" +
                "请通过环境变量 Authentication__Jwt__Secret、user-secrets 或生产配置提供独立签名密钥。");
        }

        if (!environment.IsDevelopment() && options.Secret == developmentDefaultSecret)
        {
            throw new InvalidOperationException(
                "非开发环境禁止使用开发默认 JWT 签名密钥（该值已随仓库公开），拒绝启动。" +
                "请为生产环境配置独立的 Authentication:Jwt:Secret。");
        }
    }
}
