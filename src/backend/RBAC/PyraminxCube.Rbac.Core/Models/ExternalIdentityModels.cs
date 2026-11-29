namespace PyraminxCube.Rbac.Core.Models;

/// <summary>
/// 外部身份绑定查询结果
/// </summary>
public class ExternalIdentityBinding
{
    /// <summary>
    /// 绑定记录ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 本地用户ID
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 提供方标识
    /// </summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>
    /// 主体唯一标识
    /// </summary>
    public string Subject { get; set; } = string.Empty;
}

/// <summary>
/// 自动建档结果
/// </summary>
public class ExternalIdentityProvisionResult
{
    /// <summary>
    /// 本地用户ID
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 用户名
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// 是否本次新建（false = 邮箱匹配绑定已有用户）
    /// </summary>
    public bool IsNewUser { get; set; }
}
