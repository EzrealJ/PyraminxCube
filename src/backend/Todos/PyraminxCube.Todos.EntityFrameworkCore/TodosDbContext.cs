using Microsoft.EntityFrameworkCore;
using PyraminxCube.Todos.EntityFrameworkCore.Entities;

namespace PyraminxCube.Todos.EntityFrameworkCore;

/// <summary>
/// 待办中心 DbContext（独立库，单独建表与部署）
/// </summary>
public class TodosDbContext(DbContextOptions<TodosDbContext> options) : DbContext(options)
{
    /// <summary>
    /// 待办集合
    /// </summary>
    public DbSet<Todo> Todos => Set<Todo>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Todo>();

        entity.ToTable("todos");

        entity.HasKey(e => e.Id);
        entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
        entity.Property(e => e.Description).HasMaxLength(2000);

        // 常用查询路径：租户 + 状态 + 优先级
        entity.HasIndex(e => new { e.TenantId, e.Status, e.Priority });
        entity.HasIndex(e => new { e.TenantId, e.DueAt });
    }
}
