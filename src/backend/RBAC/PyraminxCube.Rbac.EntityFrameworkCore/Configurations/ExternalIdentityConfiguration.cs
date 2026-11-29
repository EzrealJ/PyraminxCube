using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Configurations
{
    /// <summary>
    /// 用户外部身份绑定配置
    /// </summary>
    public class ExternalIdentityConfiguration : IEntityTypeConfiguration<RbacUserExternalIdentity>
    {
        public void Configure(EntityTypeBuilder<RbacUserExternalIdentity> builder)
        {
            builder.ToTable("rbac_user_external_identities");

            builder.Property(e => e.UserId).IsRequired();
            builder.Property(e => e.Provider).HasMaxLength(64).IsRequired();
            builder.Property(e => e.Subject).HasMaxLength(256).IsRequired();
            builder.Property(e => e.Email).HasMaxLength(256);

            // 同一提供方的同一主体只能绑定一条
            builder.HasIndex(e => new { e.Provider, e.Subject }).IsUnique();
            builder.HasIndex(e => e.UserId);
        }
    }
}
