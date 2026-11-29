using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;

namespace PyraminxCube.Rbac.EntityFrameworkCore
{
    /// <summary>
    /// RBAC数据库上下文
    /// </summary>
    public class RbacDbContext : DbContext
    {
        public RbacDbContext(DbContextOptions<RbacDbContext> options) : base(options)
        {
        }

        #region 用户模块
        public DbSet<RbacUser> Users => Set<RbacUser>();
        public DbSet<RbacUserProfile> UserProfiles => Set<RbacUserProfile>();
        #endregion

        #region 角色模块
        public DbSet<RbacRole> Roles => Set<RbacRole>();
        public DbSet<RbacUserRole> UserRoles => Set<RbacUserRole>();
        public DbSet<RbacUserExternalIdentity> UserExternalIdentities => Set<RbacUserExternalIdentity>();
        #endregion

        #region API权限模块
        public DbSet<RbacApiGroup> ApiGroups => Set<RbacApiGroup>();
        public DbSet<RbacApiPermission> ApiPermissions => Set<RbacApiPermission>();
        public DbSet<RbacApiGroupMapping> ApiGroupMappings => Set<RbacApiGroupMapping>();
        public DbSet<RbacRoleApiPermission> RoleApiPermissions => Set<RbacRoleApiPermission>();
        #endregion

        #region 功能权限模块
        public DbSet<RbacFeaturePermission> FeaturePermissions => Set<RbacFeaturePermission>();
        public DbSet<RbacRoleFeaturePermission> RoleFeaturePermissions => Set<RbacRoleFeaturePermission>();
        public DbSet<RbacFeatureApiMapping> FeatureApiMappings => Set<RbacFeatureApiMapping>();
        #endregion

        #region 数据权限模块
        public DbSet<RbacDataDimension> DataDimensions => Set<RbacDataDimension>();
        public DbSet<RbacDataScope> DataScopes => Set<RbacDataScope>();
        public DbSet<RbacRoleDataScope> RoleDataScopes => Set<RbacRoleDataScope>();
        public DbSet<RbacRoleDataScopeFlag> RoleDataScopeFlags => Set<RbacRoleDataScopeFlag>();
        public DbSet<RbacDataDimensionMapping> DataDimensionMappings => Set<RbacDataDimensionMapping>();
        #endregion

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 应用所有实体配置
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(RbacDbContext).Assembly);

            // 全局查询过滤器：软删除
            ConfigureSoftDeleteFilter(modelBuilder);

            // SQLite 提供程序不支持 DateTimeOffset 的比较与 ORDER BY 翻译，
            // 统一转换为 UTC ticks（long）存储，保证排序/过滤可翻译且字典序正确
            if (Database.IsSqlite())
            {
                ConfigureSqliteDateTimeOffsetConversion(modelBuilder);
            }
        }

        /// <summary>
        /// 为 SQLite 提供程序的所有 DateTimeOffset 属性配置值转换（UTC ticks）
        /// </summary>
        /// <param name="modelBuilder">模型构建器</param>
        private static void ConfigureSqliteDateTimeOffsetConversion(ModelBuilder modelBuilder)
        {
            var converter = new ValueConverter<DateTimeOffset, long>(
                d => d.UtcTicks,
                l => new DateTimeOffset(l, TimeSpan.Zero));
            var comparer = new ValueComparer<DateTimeOffset>(
                (a, b) => a.UtcTicks == b.UtcTicks,
                d => d.UtcTicks.GetHashCode(),
                d => d);

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset))
                    {
                        modelBuilder.Entity(entityType.ClrType)
                            .Property(property.Name)
                            .HasConversion(converter, comparer);
                    }
                }
            }
        }

        private static void ConfigureSoftDeleteFilter(ModelBuilder modelBuilder)
        {
            // 租户实体的软删除过滤
            modelBuilder.Entity<RbacUser>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacUserProfile>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacRole>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacUserRole>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacRoleApiPermission>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacRoleFeaturePermission>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacDataScope>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacRoleDataScope>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacRoleDataScopeFlag>().HasQueryFilter(e => !e.IsDeleted);

            // 全局实体的软删除过滤
            modelBuilder.Entity<RbacApiGroup>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacApiPermission>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacApiGroupMapping>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacFeaturePermission>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacFeatureApiMapping>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacDataDimension>().HasQueryFilter(e => !e.IsDeleted);
            modelBuilder.Entity<RbacDataDimensionMapping>().HasQueryFilter(e => !e.IsDeleted);
        }
    }
}
