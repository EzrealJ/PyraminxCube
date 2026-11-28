namespace PyraminxCube.Web.Abstractions;

/// <summary>
/// JWT claims 契约常量：签发端（JwtTokenService）与解析端（ICurrentUser 实现）的单一事实来源。
/// 外部令牌的兼容 claim（sub / tid / name 等）不在此列，由解析端自行兼容。
/// </summary>
public static class JwtClaimNames
{
    /// <summary>用户ID</summary>
    public const string UserId = "user_id";

    /// <summary>租户ID</summary>
    public const string TenantId = "tenant_id";

    /// <summary>用户名</summary>
    public const string Username = "username";

    /// <summary>是否超级管理员</summary>
    public const string IsSuperAdmin = "is_super_admin";

    /// <summary>令牌类型（access / refresh）</summary>
    public const string TokenType = "token_type";

    /// <summary>角色ID列表（逗号分隔）</summary>
    public const string RoleIds = "role_ids";
}

/// <summary>
/// <see cref="JwtClaimNames.TokenType"/> claim 的取值
/// </summary>
public static class JwtTokenTypes
{
    /// <summary>访问令牌</summary>
    public const string Access = "access";

    /// <summary>刷新令牌</summary>
    public const string Refresh = "refresh";
}
