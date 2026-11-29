using Microsoft.EntityFrameworkCore;
using PyraminxCube.Rbac.Core.Security;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Seeding
{
    /// <summary>
    /// RBAC 初始种子数据注入器（默认租户 TenantId=1）
    /// <para>提供内置角色、API 权限目录、默认超级管理员账号等初始数据，保证系统开箱即可登录演示。</para>
    /// <para>整体幂等：每类数据按业务键判断，存在即跳过；无任何新增时不触发保存。</para>
    /// </summary>
    public class RbacDataSeeder
    {
        /// <summary>
        /// 默认租户ID
        /// </summary>
        private const long DefaultTenantId = 1;

        /// <summary>
        /// 超级管理员角色编码
        /// </summary>
        private const string SuperAdminRoleCode = "super_admin";

        /// <summary>
        /// 普通用户角色编码
        /// </summary>
        private const string NormalUserRoleCode = "user";

        /// <summary>
        /// API 权限目录（ApiCode / ApiName / Endpoint / HttpMethod）
        /// </summary>
        private static readonly (string ApiCode, string ApiName, string Endpoint, string HttpMethod)[] ApiPermissionCatalog =
        [
            ("rbac:users:list", "获取用户列表", "/api/Users", "GET"),
            ("rbac:users:create", "创建用户", "/api/Users", "POST"),
            ("rbac:users:assign-roles", "分配用户角色", "/api/Users/{id}/roles", "PUT"),
            ("rbac:users:get-permissions", "查看用户权限", "/api/Users/{id}/permissions", "GET"),
            ("rbac:roles:list", "获取角色列表", "/api/Roles", "GET"),
            ("rbac:roles:get-all", "获取全部角色", "/api/Roles/all", "GET"),
            ("rbac:roles:assign-api-permissions", "分配角色API权限", "/api/Roles/{id}/api-permissions", "PUT"),
            ("rbac:roles:get-api-permissions", "查看角色API权限", "/api/Roles/{id}/api-permissions", "GET"),
            ("rbac:roles:get-feature-permissions", "查看角色功能权限", "/api/Roles/{id}/feature-permissions", "GET"),
            ("rbac:roles:assign-feature-permissions", "分配角色功能权限", "/api/Roles/{id}/feature-permissions", "PUT"),
            ("rbac:roles:get-data-scopes", "查看角色数据权限", "/api/Roles/{id}/data-scopes", "GET"),
            ("rbac:roles:assign-data-scopes", "分配角色数据权限", "/api/Roles/{id}/data-scopes", "PUT"),
            ("rbac:api-permissions:list", "获取API权限列表", "/api/ApiPermissions", "GET"),
            ("rbac:api-permissions:get-all", "获取全部API权限", "/api/ApiPermissions/all", "GET"),
            ("rbac:permission-cache:refresh", "刷新权限缓存", "/api/PermissionCache/refresh", "POST"),
            ("rbac:audit-logs:list", "查询操作日志", "/api/AuditLogs", "GET"),
            ("rbac:audit-logs:detail", "查看操作日志详情", "/api/AuditLogs/{id}", "GET"),
            ("rbac:data-dimensions:list", "获取数据维度列表", "/api/DataDimensions", "GET"),
            ("rbac:data-dimensions:get-all", "获取全部数据维度", "/api/DataDimensions/all", "GET"),
            ("rbac:data-dimensions:detail", "查看数据维度详情", "/api/DataDimensions/{id}", "GET"),
            ("rbac:data-dimensions:create", "创建数据维度", "/api/DataDimensions", "POST"),
            ("rbac:data-dimensions:update", "更新数据维度", "/api/DataDimensions/{id}", "PUT"),
            ("rbac:data-dimensions:delete", "删除数据维度", "/api/DataDimensions/{id}", "DELETE"),
            ("rbac:data-dimensions:check-deletable", "检查数据维度可删性", "/api/DataDimensions/{id}/deletable", "GET"),
            ("rbac:data-dimensions:get-scopes", "查看维度范围值", "/api/DataDimensions/{id}/scopes", "GET"),
            ("rbac:data-dimensions:get-scope", "查看范围值详情", "/api/DataDimensions/scopes/{scopeId}", "GET"),
            ("rbac:data-dimensions:create-scope", "创建范围值", "/api/DataDimensions/{id}/scopes", "POST"),
            ("rbac:data-dimensions:update-scope", "更新范围值", "/api/DataDimensions/scopes/{scopeId}", "PUT"),
            ("rbac:data-dimensions:delete-scope", "删除范围值", "/api/DataDimensions/scopes/{scopeId}", "DELETE"),
            ("rbac:ideas:list", "查询点子", "/api/Ideas", "GET"),
            ("rbac:ideas:detail", "查看点子详情", "/api/Ideas/{id}", "GET"),
            ("rbac:ideas:create", "创建点子", "/api/Ideas", "POST"),
            ("rbac:ideas:update", "更新点子", "/api/Ideas/{id}", "PUT"),
            ("rbac:ideas:delete", "删除点子", "/api/Ideas/{id}", "DELETE"),
            ("rbac:todos:list", "查询待办", "/api/Todos", "GET"),
            ("rbac:todos:detail", "查看待办详情", "/api/Todos/{id}", "GET"),
            ("rbac:todos:create", "创建待办", "/api/Todos", "POST"),
            ("rbac:todos:update", "更新待办", "/api/Todos/{id}", "PUT"),
            ("rbac:todos:complete", "完成待办", "/api/Todos/{id}/complete", "POST"),
            ("rbac:todos:reopen", "重开待办", "/api/Todos/{id}/reopen", "POST"),
            ("rbac:todos:delete", "删除待办", "/api/Todos/{id}", "DELETE")
        ];

        /// <summary>
        /// 普通用户角色可访问的 API 权限编码
        /// </summary>
        private static readonly string[] NormalUserRoleApiCodes =
        [
            "rbac:users:get-permissions",
            "rbac:roles:get-all"
        ];

        private readonly RbacDbContext _dbContext;

        /// <summary>
        /// 初始化种子数据注入器
        /// </summary>
        /// <param name="dbContext">RBAC数据库上下文</param>
        public RbacDataSeeder(RbacDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>
        /// 注入初始种子数据（幂等，可安全重复执行）
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        public async Task SeedAsync(CancellationToken cancellationToken = default)
        {
            // 1. 内置角色（按 RoleCode 幂等）
            var superAdminRole = await EnsureRoleAsync(SuperAdminRoleCode, "超级管理员", 1, cancellationToken);
            var normalUserRole = await EnsureRoleAsync(NormalUserRoleCode, "普通用户", 2, cancellationToken);

            // 2. API 分组（全局实体，按 GroupCode 幂等）
            var systemApiGroup = await _dbContext.ApiGroups
                .FirstOrDefaultAsync(g => g.GroupCode == "rbac-system", cancellationToken);
            if (systemApiGroup == null)
            {
                systemApiGroup = new RbacApiGroup
                {
                    GroupCode = "rbac-system",
                    GroupName = "系统权限",
                    CreateTime = DateTimeOffset.UtcNow,
                    ModifyTime = DateTimeOffset.UtcNow
                };
                _dbContext.ApiGroups.Add(systemApiGroup);
            }

            // 3. API 权限目录（全局实体，按 ApiCode 幂等）
            var apiCodes = ApiPermissionCatalog.Select(p => p.ApiCode).ToArray();
            var apiPermissionMap = await _dbContext.ApiPermissions
                .Where(p => apiCodes.Contains(p.ApiCode))
                .ToDictionaryAsync(p => p.ApiCode, cancellationToken);

            foreach (var (apiCode, apiName, endpoint, httpMethod) in ApiPermissionCatalog)
            {
                if (apiPermissionMap.ContainsKey(apiCode))
                {
                    continue;
                }

                var apiPermission = new RbacApiPermission
                {
                    ApiCode = apiCode,
                    ApiName = apiName,
                    Endpoint = endpoint,
                    HttpMethod = httpMethod,
                    RequireAuth = true,
                    RequirePermission = true,
                    CreateTime = DateTimeOffset.UtcNow,
                    ModifyTime = DateTimeOffset.UtcNow
                };
                _dbContext.ApiPermissions.Add(apiPermission);
                apiPermissionMap[apiCode] = apiPermission;
            }

            // 4. 默认超级管理员用户（按 Username 幂等）
            var adminUser = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.TenantId == DefaultTenantId && u.Username == "admin", cancellationToken);
            if (adminUser == null)
            {
                adminUser = new RbacUser
                {
                    TenantId = DefaultTenantId,
                    Username = "admin",
                    Email = "admin@pyraminx.local",
                    Password = PasswordHasher.Hash("Admin@123456"),
                    Status = 1,
                    IsSuperAdmin = true,
                    Profile = new RbacUserProfile
                    {
                        TenantId = DefaultTenantId,
                        Nickname = "系统管理员",
                        CreateTime = DateTimeOffset.UtcNow,
                        ModifyTime = DateTimeOffset.UtcNow
                    },
                    CreateTime = DateTimeOffset.UtcNow,
                    ModifyTime = DateTimeOffset.UtcNow
                };
                _dbContext.Users.Add(adminUser);
            }
            else if (!await _dbContext.UserProfiles.AnyAsync(p => p.TenantId == DefaultTenantId && p.UserId == adminUser.Id, cancellationToken))
            {
                // 补齐缺失的用户扩展信息（正常情况下随用户一并创建）
                _dbContext.UserProfiles.Add(new RbacUserProfile
                {
                    TenantId = DefaultTenantId,
                    UserId = adminUser.Id,
                    Nickname = "系统管理员",
                    CreateTime = DateTimeOffset.UtcNow,
                    ModifyTime = DateTimeOffset.UtcNow
                });
            }

            // 5. 用户-角色关联：admin → super_admin
            await EnsureUserRoleAsync(adminUser, superAdminRole, cancellationToken);

            // 6. 角色-API 权限关联：super_admin 分配目录全部权限
            foreach (var apiCode in apiCodes)
            {
                await EnsureRoleApiPermissionAsync(superAdminRole, apiPermissionMap[apiCode], cancellationToken);
            }

            // 7. 角色-API 权限关联：user 仅分配只读权限
            foreach (var apiCode in NormalUserRoleApiCodes)
            {
                await EnsureRoleApiPermissionAsync(normalUserRole, apiPermissionMap[apiCode], cancellationToken);
            }

            // 8. 无任何新增则不保存；否则统一保存一次
            if (_dbContext.ChangeTracker.Entries().Any(e => e.State == EntityState.Added))
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        /// <summary>
        /// 确保内置角色存在（按角色编码幂等）
        /// </summary>
        /// <param name="roleCode">角色编码</param>
        /// <param name="roleName">角色名称</param>
        /// <param name="sortOrder">排序号</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>已存在或新建的角色实体</returns>
        private async Task<RbacRole> EnsureRoleAsync(string roleCode, string roleName, int sortOrder, CancellationToken cancellationToken)
        {
            var role = await _dbContext.Roles
                .FirstOrDefaultAsync(r => r.TenantId == DefaultTenantId && r.RoleCode == roleCode, cancellationToken);

            if (role == null)
            {
                role = new RbacRole
                {
                    TenantId = DefaultTenantId,
                    RoleCode = roleCode,
                    RoleName = roleName,
                    SortOrder = sortOrder,
                    CreateTime = DateTimeOffset.UtcNow,
                    ModifyTime = DateTimeOffset.UtcNow
                };
                _dbContext.Roles.Add(role);
            }

            return role;
        }

        /// <summary>
        /// 确保用户-角色关联存在（按 UserId + RoleId 幂等）
        /// </summary>
        /// <param name="user">用户实体</param>
        /// <param name="role">角色实体</param>
        /// <param name="cancellationToken">取消令牌</param>
        private async Task EnsureUserRoleAsync(RbacUser user, RbacRole role, CancellationToken cancellationToken)
        {
            // 关联双方均已持久化时才查询是否已存在；任一为本次新增实体（Id 未生成）时关联必然不存在
            if (user.Id != 0 && role.Id != 0)
            {
                var exists = await _dbContext.UserRoles.AnyAsync(ur =>
                    ur.TenantId == DefaultTenantId && ur.UserId == user.Id && ur.RoleId == role.Id,
                    cancellationToken);
                if (exists)
                {
                    return;
                }
            }

            _dbContext.UserRoles.Add(new RbacUserRole
            {
                TenantId = DefaultTenantId,
                User = user,
                Role = role,
                CreateTime = DateTimeOffset.UtcNow,
                ModifyTime = DateTimeOffset.UtcNow
            });
        }

        /// <summary>
        /// 确保角色-API 权限关联存在（按 RoleId + ApiPermissionId 幂等）
        /// </summary>
        /// <param name="role">角色实体</param>
        /// <param name="apiPermission">API权限实体</param>
        /// <param name="cancellationToken">取消令牌</param>
        private async Task EnsureRoleApiPermissionAsync(RbacRole role, RbacApiPermission apiPermission, CancellationToken cancellationToken)
        {
            // 关联双方均已持久化时才查询是否已存在；任一为本次新增实体（Id 未生成）时关联必然不存在
            if (role.Id != 0 && apiPermission.Id != 0)
            {
                var exists = await _dbContext.RoleApiPermissions.AnyAsync(rap =>
                    rap.TenantId == DefaultTenantId && rap.RoleId == role.Id && rap.ApiPermissionId == apiPermission.Id,
                    cancellationToken);
                if (exists)
                {
                    return;
                }
            }

            _dbContext.RoleApiPermissions.Add(new RbacRoleApiPermission
            {
                TenantId = DefaultTenantId,
                Role = role,
                ApiPermission = apiPermission,
                CreateTime = DateTimeOffset.UtcNow,
                ModifyTime = DateTimeOffset.UtcNow
            });
        }
    }
}
