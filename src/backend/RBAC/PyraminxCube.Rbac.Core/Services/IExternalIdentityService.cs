using PyraminxCube.Rbac.Core.Models;

namespace PyraminxCube.Rbac.Core.Services;

/// <summary>
/// 外部身份联合服务契约：OIDC 等外部登录的绑定与自动建档
/// </summary>
public interface IExternalIdentityService
{
    /// <summary>
    /// 按提供方主体查绑定
    /// </summary>
    /// <param name="provider">提供方标识</param>
    /// <param name="subject">主体唯一标识</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task<ExternalIdentityBinding?> FindByProviderSubjectAsync(
        string provider, string subject, CancellationToken cancellationToken = default);

    /// <summary>
    /// 绑定外部身份到已有用户
    /// </summary>
    /// <param name="userId">本地用户ID</param>
    /// <param name="provider">提供方标识</param>
    /// <param name="subject">主体唯一标识</param>
    /// <param name="email">提供方邮箱（可空）</param>
    /// <param name="tenantId">租户ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task BindAsync(long userId, string provider, string subject, string? email, long tenantId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 自动建档：已有绑定直接返回；否则按邮箱匹配绑定已有用户，匹配不到则新建用户并绑定
    /// </summary>
    /// <param name="provider">提供方标识</param>
    /// <param name="subject">主体唯一标识</param>
    /// <param name="email">提供方邮箱（匹配与建档依据）</param>
    /// <param name="displayName">显示名（新建用户的昵称）</param>
    /// <param name="tenantId">租户ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task<ExternalIdentityProvisionResult> AutoProvisionAsync(
        string provider, string subject, string? email, string? displayName, long tenantId,
        CancellationToken cancellationToken = default);
}
