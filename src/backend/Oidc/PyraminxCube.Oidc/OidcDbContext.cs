using Microsoft.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore.Models;

namespace PyraminxCube.Oidc;

/// <summary>
/// OIDC 提供方 DbContext（OpenIddict 默认实体：应用/授权/令牌/作用域，独立库）
/// </summary>
public class OidcDbContext(DbContextOptions<OidcDbContext> options) : DbContext(options)
{
    /// <summary>
    /// 客户端应用集合
    /// </summary>
    public DbSet<OpenIddictEntityFrameworkCoreApplication> Applications => Set<OpenIddictEntityFrameworkCoreApplication>();

    /// <summary>
    /// 授权记录集合
    /// </summary>
    public DbSet<OpenIddictEntityFrameworkCoreAuthorization> Authorizations => Set<OpenIddictEntityFrameworkCoreAuthorization>();

    /// <summary>
    /// 令牌记录集合
    /// </summary>
    public DbSet<OpenIddictEntityFrameworkCoreToken> Tokens => Set<OpenIddictEntityFrameworkCoreToken>();

    /// <summary>
    /// 作用域集合
    /// </summary>
    public DbSet<OpenIddictEntityFrameworkCoreScope> Scopes => Set<OpenIddictEntityFrameworkCoreScope>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // OpenIddict 默认实体映射（主键 long：ReplaceDefaultEntities 已在注册扩展中设置）
        modelBuilder.UseOpenIddict();
    }
}
