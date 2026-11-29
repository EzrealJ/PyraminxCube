using PyraminxCube.Rbac.EntityFrameworkCore.Entities;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Entities
{
    /// <summary>
    /// 用户外部身份绑定（OIDC 联合登录：一个外部账号对应一条，(Provider, Subject) 唯一）
    /// </summary>
    public class RbacUserExternalIdentity : RbacEntity
    {
        /// <summary>
        /// 本地用户ID
        /// </summary>
        public long UserId { get; set; }

        /// <summary>
        /// 身份提供方标识（如 authentik / google / entra）
        /// </summary>
        public string Provider { get; set; } = string.Empty;

        /// <summary>
        /// 提供方内的主体唯一标识（id_token 的 sub）
        /// </summary>
        public string Subject { get; set; } = string.Empty;

        /// <summary>
        /// 提供方返回的邮箱（冗余存储，便于排查）
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// 绑定时间
        /// </summary>
        public DateTimeOffset BindTime { get; set; }
    }
}
