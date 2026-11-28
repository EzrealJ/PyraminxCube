using Microsoft.EntityFrameworkCore;
using PyraminxCube.Ideas.EntityFrameworkCore.Entities;

namespace PyraminxCube.Ideas.EntityFrameworkCore;

/// <summary>
/// 点子库 DbContext（独立库，单独建表与部署）
/// </summary>
public class IdeasDbContext(DbContextOptions<IdeasDbContext> options) : DbContext(options)
{
    /// <summary>
    /// 点子集合
    /// </summary>
    public DbSet<Idea> Ideas => Set<Idea>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Idea>();

        entity.ToTable("ideas");

        entity.HasKey(e => e.Id);
        entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
        entity.Property(e => e.Content).IsRequired();
        entity.Property(e => e.Tags).HasMaxLength(500);

        // 常用查询路径：租户 + 状态、租户 + 时间倒序
        entity.HasIndex(e => new { e.TenantId, e.Status });
        entity.HasIndex(e => new { e.TenantId, e.ModifyTime });
    }
}
