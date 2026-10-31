namespace PyraminxCube.Applications.WebApp.Auth;

/// <summary>
/// JWT 认证配置选项（对应 appsettings.json 的 Authentication:Jwt 节点）
/// </summary>
public class JwtOptions
{
    /// <summary>
    /// 签名密钥（至少 32 字符）
    /// </summary>
    public string Secret { get; set; } = string.Empty;

    /// <summary>
    /// 签发者
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// 受众
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// 访问令牌有效期（分钟）
    /// </summary>
    public int AccessTokenExpiresMinutes { get; set; } = 120;

    /// <summary>
    /// 刷新令牌有效期（天）
    /// </summary>
    public int RefreshTokenExpiresDays { get; set; } = 7;
}
