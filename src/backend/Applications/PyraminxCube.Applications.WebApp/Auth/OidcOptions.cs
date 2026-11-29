namespace PyraminxCube.Applications.WebApp.Auth;

/// <summary>
/// OIDC 依赖方（RP）配置选项（对应 appsettings.json 的 Authentication:Oidc 节点）
/// </summary>
public class OidcOptions
{
    /// <summary>
    /// 是否启用外部登录（未启用时 OIDC 端点返回 404，密码登录不受影响）
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 登录按钮显示名（如：企业账号 / Authentik）
    /// </summary>
    public string DisplayName { get; set; } = "外部账号";

    /// <summary>
    /// 提供方标识（写入外部身份绑定表，如 authentik / google）
    /// </summary>
    public string Provider { get; set; } = "oidc";

    /// <summary>
    /// IdP 签发方地址（用于发现文档 {Authority}/.well-known/openid-configuration）
    /// </summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>
    /// 客户端ID
    /// </summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// 客户端密钥（机密客户端）
    /// </summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// 请求的作用域（默认 openid profile email）
    /// </summary>
    public string Scopes { get; set; } = "openid profile email offline_access";

    /// <summary>
    /// 注册在 IdP 的回调地址（须与 IdP 客户端配置完全一致）
    /// </summary>
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>
    /// 登录完成后的前端回跳地址（如 http://host:port/oidc/callback）
    /// </summary>
    public string FrontendCallbackUrl { get; set; } = string.Empty;
}
