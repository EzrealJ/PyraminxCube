namespace PyraminxCube.Web.Abstractions;

/// <summary>
/// 令牌对（访问令牌 + 刷新令牌）
/// </summary>
public class TokenPair
{
    /// <summary>
    /// 访问令牌
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// 刷新令牌
    /// </summary>
    public string RefreshToken { get; set; } = string.Empty;

    /// <summary>
    /// 访问令牌有效期（秒）
    /// </summary>
    public int ExpiresInSeconds { get; set; }
}
