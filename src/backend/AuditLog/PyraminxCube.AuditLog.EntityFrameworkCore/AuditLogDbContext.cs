using Microsoft.EntityFrameworkCore;
using PyraminxCube.AuditLog.EntityFrameworkCore.Entities;

namespace PyraminxCube.AuditLog.EntityFrameworkCore;

/// <summary>
/// 审计日志 DbContext（独立于业务库，单独建表与部署）
/// </summary>
public class AuditLogDbContext(DbContextOptions<AuditLogDbContext> options) : DbContext(options)
{
    /// <summary>
    /// 操作日志集合
    /// </summary>
    public DbSet<OperationLog> OperationLogs => Set<OperationLog>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<OperationLog>();

        entity.ToTable("operation_logs");

        entity.HasKey(e => e.Id);
        entity.Property(e => e.Username).HasMaxLength(64).IsRequired();
        entity.Property(e => e.Module).HasMaxLength(32).IsRequired();
        entity.Property(e => e.Action).HasMaxLength(32).IsRequired();
        entity.Property(e => e.TargetType).HasMaxLength(32).IsRequired();
        entity.Property(e => e.TargetName).HasMaxLength(128);
        entity.Property(e => e.IpAddress).HasMaxLength(64);
        entity.Property(e => e.UserAgent).HasMaxLength(512);
        entity.Property(e => e.BeforeData);
        entity.Property(e => e.AfterData);

        // 常用查询路径：租户 + 时间倒序、租户 + 模块
        entity.HasIndex(e => new { e.TenantId, e.CreateTime });
        entity.HasIndex(e => new { e.TenantId, e.Module });
    }
}
