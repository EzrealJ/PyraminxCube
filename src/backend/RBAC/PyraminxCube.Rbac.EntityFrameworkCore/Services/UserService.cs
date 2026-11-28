using Microsoft.EntityFrameworkCore;
using PyraminxCube.Rbac.Core.Abstractions;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.Core.Models.Dto;
using PyraminxCube.Rbac.Core.Services;
using PyraminxCube.Rbac.Core.Security;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;
using DataScopeFlag = PyraminxCube.Rbac.Core.Models.DataScopeFlag;
using DataScopeValue = PyraminxCube.Rbac.Core.Models.DataScopeValue;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Services
{
    /// <summary>
    /// 用户服务实现
    /// </summary>
    public class UserService : IUserService
    {
        private readonly RbacDbContext _dbContext;
        private readonly IPermissionCache _permissionCache;

        public UserService(RbacDbContext dbContext, IPermissionCache permissionCache)
        {
            _dbContext = dbContext;
            _permissionCache = permissionCache;
        }

        #region U-001 用户列表

        public async Task<PagedResult<UserListItem>> GetPagedListAsync(
            long tenantId,
            UserQueryParams queryParams,
            CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Users
                .Where(u => u.TenantId == tenantId);

            // 应用过滤条件
            if (!string.IsNullOrWhiteSpace(queryParams.Username))
            {
                query = query.Where(u => u.Username.Contains(queryParams.Username));
            }

            if (!string.IsNullOrWhiteSpace(queryParams.Email))
            {
                query = query.Where(u => u.Email.Contains(queryParams.Email));
            }

            if (queryParams.Status.HasValue)
            {
                query = query.Where(u => u.Status == queryParams.Status.Value);
            }

            if (queryParams.CreatedTimeStart.HasValue)
            {
                query = query.Where(u => u.CreateTime >= queryParams.CreatedTimeStart.Value);
            }

            if (queryParams.CreatedTimeEnd.HasValue)
            {
                query = query.Where(u => u.CreateTime <= queryParams.CreatedTimeEnd.Value);
            }

            // 获取总数
            var totalCount = await query.CountAsync(cancellationToken);

            // 分页查询
            var users = await query
                .OrderByDescending(u => u.CreateTime)
                .Skip((queryParams.PageIndex - 1) * queryParams.PageSize)
                .Take(queryParams.PageSize)
                .Select(u => new UserListItem
                {
                    Id = u.Id,
                    Username = u.Username,
                    Email = u.Email,
                    Status = u.Status,
                    IsSuperAdmin = u.IsSuperAdmin,
                    Nickname = u.Profile != null ? u.Profile.Nickname : null,
                    Avatar = u.Profile != null ? u.Profile.Avatar : null,
                    CreatedTime = u.CreateTime
                })
                .ToListAsync(cancellationToken);

            // 获取用户角色
            var userIds = users.Select(u => u.Id).ToList();
            var userRoles = await _dbContext.UserRoles
                .Where(ur => userIds.Contains(ur.UserId) && ur.TenantId == tenantId)
                .Join(_dbContext.Roles,
                    ur => ur.RoleId,
                    r => r.Id,
                    (ur, r) => new { ur.UserId, Role = r })
                .ToListAsync(cancellationToken);

            // 组装角色信息
            foreach (var user in users)
            {
                user.Roles = userRoles
                    .Where(ur => ur.UserId == user.Id)
                    .Select(ur => new UserRoleInfo
                    {
                        Id = ur.Role.Id,
                        RoleCode = ur.Role.RoleCode,
                        RoleName = ur.Role.RoleName
                    })
                    .ToList();
            }

            return new PagedResult<UserListItem>
            {
                Items = users,
                TotalCount = totalCount,
                PageIndex = queryParams.PageIndex,
                PageSize = queryParams.PageSize
            };
        }

        #endregion

        #region U-002 新增用户

        public async Task<long> CreateAsync(
            long tenantId,
            CreateUserRequest request,
            CancellationToken cancellationToken = default)
        {
            // 检查用户名是否已存在
            if (await _dbContext.Users.AnyAsync(u => u.Username == request.Username && u.TenantId == tenantId, cancellationToken))
            {
                throw new InvalidOperationException($"用户名 '{request.Username}' 已存在");
            }

            // 检查邮箱是否已存在
            if (await _dbContext.Users.AnyAsync(u => u.Email == request.Email && u.TenantId == tenantId, cancellationToken))
            {
                throw new InvalidOperationException($"邮箱 '{request.Email}' 已存在");
            }

            // 创建用户
            var user = new RbacUser
            {
                TenantId = tenantId,
                Username = request.Username,
                Email = request.Email,
                Password = PasswordHasher.Hash(request.Password),
                Status = 1,
                IsSuperAdmin = request.IsSuperAdmin,
                CreateTime = DateTimeOffset.UtcNow,
                ModifyTime = DateTimeOffset.UtcNow
            };

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // 创建用户扩展信息
            var profile = new RbacUserProfile
            {
                TenantId = tenantId,
                UserId = user.Id,
                Nickname = request.Nickname,
                PhoneNumber = request.PhoneNumber,
                CreateTime = DateTimeOffset.UtcNow,
                ModifyTime = DateTimeOffset.UtcNow
            };

            _dbContext.UserProfiles.Add(profile);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // 分配角色
            if (request.RoleIds.Count > 0)
            {
                foreach (var roleId in request.RoleIds)
                {
                    var userRole = new RbacUserRole
                    {
                        TenantId = tenantId,
                        UserId = user.Id,
                        RoleId = roleId,
                        CreateTime = DateTimeOffset.UtcNow,
                        ModifyTime = DateTimeOffset.UtcNow
                    };
                    _dbContext.UserRoles.Add(userRole);
                }
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            return user.Id;
        }

        #endregion

        #region U-003 编辑用户

        public async Task UpdateAsync(
            long tenantId,
            UpdateUserRequest request,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == request.Id && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {request.Id})");
            }

            // 检查邮箱是否被其他用户使用
            if (await _dbContext.Users.AnyAsync(u => u.Email == request.Email && u.Id != request.Id && u.TenantId == tenantId, cancellationToken))
            {
                throw new InvalidOperationException($"邮箱 '{request.Email}' 已被其他用户使用");
            }

            // 更新用户基本信息
            user.Email = request.Email;
            user.ModifyTime = DateTimeOffset.UtcNow;

            // 更新用户扩展信息
            var profile = await _dbContext.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == user.Id && p.TenantId == tenantId, cancellationToken);

            if (profile == null)
            {
                profile = new RbacUserProfile
                {
                    TenantId = tenantId,
                    UserId = user.Id,
                    CreateTime = DateTimeOffset.UtcNow
                };
                _dbContext.UserProfiles.Add(profile);
            }

            profile.Nickname = request.Nickname;
            profile.PhoneNumber = request.PhoneNumber;
            profile.Gender = request.Gender ?? 0;
            profile.Birthday = request.Birthday;
            profile.Address = request.Address;
            profile.Bio = request.Bio;
            profile.ModifyTime = DateTimeOffset.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        #endregion

        #region U-004 删除用户

        public async Task DeleteAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            if (user.IsSuperAdmin)
            {
                throw new InvalidOperationException("不能删除超级管理员");
            }

            // 软删除用户
            user.IsDeleted = true;
            user.ModifyTime = DateTimeOffset.UtcNow;

            // 软删除用户扩展信息
            var profile = await _dbContext.UserProfiles
                .FirstOrDefaultAsync(p => p.UserId == userId && p.TenantId == tenantId, cancellationToken);
            if (profile != null)
            {
                profile.IsDeleted = true;
                profile.ModifyTime = DateTimeOffset.UtcNow;
            }

            // 软删除用户角色关联
            var userRoles = await _dbContext.UserRoles
                .Where(ur => ur.UserId == userId && ur.TenantId == tenantId)
                .ToListAsync(cancellationToken);
            foreach (var userRole in userRoles)
            {
                userRole.IsDeleted = true;
                userRole.ModifyTime = DateTimeOffset.UtcNow;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            // 删除后立即失效权限缓存，确保被删除用户的权限即时收回
            await _permissionCache.RemoveAsync(userId, tenantId, cancellationToken);
        }

        #endregion

        #region U-005 启用/禁用用户

        public async Task EnableAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            user.Status = 1;
            user.ModifyTime = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);

            // 状态变更后立即失效权限缓存：禁用期间缓存的是空权限，重新启用后需回源重载
            await _permissionCache.RemoveAsync(userId, tenantId, cancellationToken);
        }

        public async Task DisableAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            if (user.IsSuperAdmin)
            {
                throw new InvalidOperationException("不能禁用超级管理员");
            }

            user.Status = 0;
            user.ModifyTime = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);

            // 禁用后立即失效权限缓存，确保权限即时生效
            await _permissionCache.RemoveAsync(userId, tenantId, cancellationToken);
        }

        public async Task<bool> ToggleStatusAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {userId})");
            }

            if (user.IsSuperAdmin && user.Status == 1)
            {
                throw new InvalidOperationException("不能禁用超级管理员");
            }

            user.Status = user.Status == 1 ? 0 : 1;
            user.ModifyTime = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);

            // 状态变更后立即失效权限缓存，确保权限即时生效（PATCH {id}/status 走本方法）
            await _permissionCache.RemoveAsync(userId, tenantId, cancellationToken);

            return user.Status == 1;
        }

        #endregion

        #region U-006 重置密码

        public async Task ResetPasswordAsync(
            long tenantId,
            ResetPasswordRequest request,
            CancellationToken cancellationToken = default)
        {
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == request.UserId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {request.UserId})");
            }

            user.Password = PasswordHasher.Hash(request.NewPassword);
            user.ModifyTime = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        #endregion

        #region U-007 分配角色

        public async Task AssignRolesAsync(
            long tenantId,
            AssignRolesRequest request,
            CancellationToken cancellationToken = default)
        {
            // 验证用户是否存在
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == request.UserId && u.TenantId == tenantId, cancellationToken);

            if (user == null)
            {
                throw new InvalidOperationException($"用户不存在 (ID: {request.UserId})");
            }

            // 验证所有目标角色存在
            if (request.RoleIds.Count > 0)
            {
                var validRoleIds = await _dbContext.Roles
                    .Where(r => r.TenantId == tenantId && request.RoleIds.Contains(r.Id))
                    .Select(r => r.Id)
                    .ToListAsync(cancellationToken);

                var invalidRoleId = request.RoleIds.FirstOrDefault(id => !validRoleIds.Contains(id));
                if (invalidRoleId != default)
                {
                    throw new InvalidOperationException($"角色不存在 (ID: {invalidRoleId})");
                }
            }

            var targetRoleIds = request.RoleIds.Distinct().ToHashSet();

            // 当前的活跃关联（全局查询过滤器已排除软删除行）
            var existingRoles = await _dbContext.UserRoles
                .Where(ur => ur.UserId == request.UserId && ur.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            // 全量替换语义：不再属于目标集合的关联做软删除
            foreach (var userRole in existingRoles.Where(ur => !targetRoleIds.Contains(ur.RoleId)))
            {
                userRole.IsDeleted = true;
                userRole.ModifyTime = DateTimeOffset.UtcNow;
            }

            // 需要补齐的 = 目标集合 - 当前活跃集合
            var missingRoleIds = targetRoleIds
                .Except(existingRoles.Select(ur => ur.RoleId))
                .ToHashSet();

            if (missingRoleIds.Count > 0)
            {
                // 唯一索引 (TenantId, UserId, RoleId) 不区分软删除状态，
                // 同键的历史软删行不能通过重新 INSERT 恢复（同批保存会触发 UNIQUE 冲突），改为复活（IsDeleted=false）
                var revivableCandidates = await _dbContext.UserRoles
                    .IgnoreQueryFilters()
                    .Where(ur => ur.UserId == request.UserId
                        && ur.TenantId == tenantId
                        && ur.IsDeleted
                        && missingRoleIds.Contains(ur.RoleId))
                    .ToListAsync(cancellationToken);

                foreach (var userRole in revivableCandidates
                    .GroupBy(ur => ur.RoleId)
                    .Select(group => group.First()))
                {
                    userRole.IsDeleted = false;
                    userRole.ModifyTime = DateTimeOffset.UtcNow;
                    missingRoleIds.Remove(userRole.RoleId);
                }

                // 从未分配过的角色才插入新行
                foreach (var roleId in missingRoleIds)
                {
                    _dbContext.UserRoles.Add(new RbacUserRole
                    {
                        TenantId = tenantId,
                        UserId = request.UserId,
                        RoleId = roleId,
                        CreateTime = DateTimeOffset.UtcNow,
                        ModifyTime = DateTimeOffset.UtcNow
                    });
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            // 角色变更后立即失效权限缓存，确保权限即时生效
            await _permissionCache.RemoveAsync(request.UserId, tenantId, cancellationToken);
        }

        public async Task<List<long>> GetUserRoleIdsAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.UserRoles
                .Where(ur => ur.UserId == userId && ur.TenantId == tenantId)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);
        }

        #endregion

        #region U-008 查看用户权限

        public async Task<UserPermissions> GetUserPermissionsAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            var permissions = new UserPermissions
            {
                UserId = userId,
                TenantId = tenantId
            };

            // 与授权链路（PermissionService）保持一致：用户不存在或被禁用时不授予任何权限
            var userActive = await _dbContext.Users
                .AnyAsync(u => u.Id == userId && u.TenantId == tenantId && u.Status == 1, cancellationToken);
            if (!userActive)
            {
                return permissions;
            }

            // 超管直通（与授权链路 ApiPermissionHandler 的超管语义一致）：
            // 授予全部启用的 API 权限与功能权限，不依赖角色分配记录
            var isSuperAdmin = await _dbContext.Users
                .AnyAsync(u => u.Id == userId && u.TenantId == tenantId && u.Status == 1 && u.IsSuperAdmin,
                    cancellationToken);
            if (isSuperAdmin)
            {
                permissions.ApiPermissions = [.. await _dbContext.ApiPermissions
                    .Select(ap => ap.ApiCode)
                    .ToListAsync(cancellationToken)];
                permissions.FeaturePermissions = [.. await _dbContext.FeaturePermissions
                    .Where(f => f.Status == 1)
                    .Select(fp => fp.FeatureCode)
                    .ToListAsync(cancellationToken)];
                // 数据范围执行侧对超管直通，此处无需配置记录
                return permissions;
            }

            // 获取用户的所有角色ID
            var roleIds = await _dbContext.UserRoles
                .Where(ur => ur.UserId == userId && ur.TenantId == tenantId)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);

            if (roleIds.Count == 0)
            {
                return permissions;
            }

            // 获取所有角色的 API 权限（并集）
            var apiCodes = await _dbContext.RoleApiPermissions
                .Where(rap => roleIds.Contains(rap.RoleId) && rap.TenantId == tenantId)
                .Join(_dbContext.ApiPermissions,
                    rap => rap.ApiPermissionId,
                    ap => ap.Id,
                    (rap, ap) => ap.ApiCode)
                .Distinct()
                .ToListAsync(cancellationToken);

            permissions.ApiPermissions = [.. apiCodes];

            // 获取所有角色的功能权限（并集）
            var featureCodes = await _dbContext.RoleFeaturePermissions
                .Where(rfp => roleIds.Contains(rfp.RoleId) && rfp.TenantId == tenantId)
                .Join(_dbContext.FeaturePermissions,
                    rfp => rfp.FeaturePermissionId,
                    fp => fp.Id,
                    (rfp, fp) => fp.FeatureCode)
                .Distinct()
                .ToListAsync(cancellationToken);

            permissions.FeaturePermissions = [.. featureCodes];

            // 获取数据权限
            permissions.DataScopes = await LoadDataScopesAsync(roleIds, tenantId, cancellationToken);

            return permissions;
        }

        public async Task<List<FeaturePermissionInfo>> GetUserFeatureTreeAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            var permissions = await GetUserPermissionsAsync(tenantId, userId, cancellationToken);

            // 获取用户有权限的功能
            var featureCodes = permissions.FeaturePermissions;

            var features = await _dbContext.FeaturePermissions
                .Where(f => featureCodes.Contains(f.FeatureCode))
                .OrderBy(f => f.SortOrder)
                .Select(f => new FeaturePermissionInfo
                {
                    FeatureCode = f.FeatureCode,
                    FeatureName = f.FeatureName,
                    FeatureType = f.FeatureType,
                    ParentCode = f.ParentCode,
                    Path = f.Path,
                    Icon = f.Icon,
                    SortOrder = f.SortOrder
                })
                .ToListAsync(cancellationToken);

            // 构建树形结构
            return BuildFeatureTree(features);
        }

        #endregion

        #region 用户认证

        /// <summary>
        /// 用户名密码认证
        /// </summary>
        public async Task<AuthenticateResult?> AuthenticateAsync(
            long tenantId,
            string username,
            string password,
            CancellationToken cancellationToken = default)
        {
            // 按租户+用户名查找用户（软删除用户会被全局过滤器排除，属于预期行为）
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Username == username, cancellationToken);

            // 用户不存在或密码错误
            if (user == null || !PasswordHasher.Verify(password, user.Password))
            {
                return null;
            }

            // 账户被禁用
            if (user.Status == 0)
            {
                throw new InvalidOperationException("账户已被禁用");
            }

            // 查询用户角色
            var roleIds = await _dbContext.UserRoles
                .Where(ur => ur.UserId == user.Id && ur.TenantId == tenantId)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);

            // 查询用户昵称
            var nickname = await _dbContext.UserProfiles
                .Where(p => p.UserId == user.Id && p.TenantId == tenantId)
                .Select(p => p.Nickname)
                .FirstOrDefaultAsync(cancellationToken);

            return new AuthenticateResult
            {
                UserId = user.Id,
                Username = user.Username,
                Nickname = nickname,
                IsSuperAdmin = user.IsSuperAdmin,
                RoleIds = roleIds
            };
        }

        /// <summary>
        /// 获取处于启用状态的用户安全信息（刷新令牌时查库校验用户状态，并重读最新角色）
        /// </summary>
        public async Task<AuthenticateResult?> GetActiveUserAsync(
            long tenantId,
            long userId,
            CancellationToken cancellationToken = default)
        {
            // 软删除用户会被全局过滤器排除
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, cancellationToken);

            // 用户不存在、已删除或已禁用：不允许刷新令牌
            if (user == null || user.Status == 0)
            {
                return null;
            }

            // 角色以数据库当前状态为准（角色被收回后立即无法通过刷新续期获得旧角色）
            var roleIds = await _dbContext.UserRoles
                .Where(ur => ur.UserId == user.Id && ur.TenantId == tenantId)
                .Select(ur => ur.RoleId)
                .ToListAsync(cancellationToken);

            return new AuthenticateResult
            {
                UserId = user.Id,
                Username = user.Username,
                IsSuperAdmin = user.IsSuperAdmin,
                RoleIds = roleIds
            };
        }

        #endregion

        #region 私有方法

        /// <summary>
        /// 加载数据权限（多角色合并逻辑）
        /// </summary>
        private async Task<Dictionary<string, DataScopeValue>> LoadDataScopesAsync(
            List<long> roleIds,
            long tenantId,
            CancellationToken cancellationToken)
        {
            var result = new Dictionary<string, DataScopeValue>();

            // 获取所有维度
            var dimensions = await _dbContext.DataDimensions
                .Select(d => d.DimensionCode)
                .ToListAsync(cancellationToken);

            foreach (var dimensionCode in dimensions)
            {
                var scopeValue = await MergeRoleDataScopesAsync(roleIds, dimensionCode, tenantId, cancellationToken);
                if (scopeValue != null)
                {
                    result[dimensionCode] = scopeValue;
                }
            }

            return result;
        }

        /// <summary>
        /// 合并多个角色的数据权限（并集合并）
        /// </summary>
        private async Task<DataScopeValue?> MergeRoleDataScopesAsync(
            List<long> roleIds,
            string dimensionCode,
            long tenantId,
            CancellationToken cancellationToken)
        {
            var dimension = await _dbContext.DataDimensions
                .FirstOrDefaultAsync(d => d.DimensionCode == dimensionCode, cancellationToken);

            if (dimension == null)
            {
                return null;
            }

            // 检查是否有 ALL 标记（任意角色有 ALL 则最终为 ALL）
            var hasAllFlag = await _dbContext.RoleDataScopeFlags
                .AnyAsync(f => roleIds.Contains(f.RoleId)
                    && f.DataDimensionId == dimension.Id
                    && f.TenantId == tenantId
                    && f.Flag == DataScopeFlag.All, cancellationToken);

            if (hasAllFlag)
            {
                return new DataScopeValue { Flag = DataScopeFlag.All };
            }

            // 检查是否有 SELF 标记
            var hasSelfFlag = await _dbContext.RoleDataScopeFlags
                .AnyAsync(f => roleIds.Contains(f.RoleId)
                    && f.DataDimensionId == dimension.Id
                    && f.TenantId == tenantId
                    && f.Flag == DataScopeFlag.Self, cancellationToken);

            // 获取所有具体的 ScopeIds（并集）
            var scopeIds = await _dbContext.RoleDataScopes
                .Where(rds => roleIds.Contains(rds.RoleId)
                    && rds.DataDimensionId == dimension.Id
                    && rds.TenantId == tenantId)
                .Select(rds => rds.ScopeId)
                .Distinct()
                .ToListAsync(cancellationToken);

            // 如果有 SELF 且无具体 ScopeIds，则返回 SELF
            if (hasSelfFlag && scopeIds.Count == 0)
            {
                return new DataScopeValue { Flag = DataScopeFlag.Self };
            }

            // 否则返回 Custom，包含具体的 ScopeIds
            return new DataScopeValue
            {
                Flag = DataScopeFlag.Custom,
                ScopeIds = [.. scopeIds]
            };
        }

        /// <summary>
        /// 构建功能树
        /// </summary>
        private static List<FeaturePermissionInfo> BuildFeatureTree(List<FeaturePermissionInfo> features)
        {
            var lookup = features.ToLookup(f => f.ParentCode);
            var roots = features.Where(f => string.IsNullOrEmpty(f.ParentCode)).ToList();

            foreach (var root in roots)
            {
                BuildChildren(root, lookup);
            }

            return roots;
        }

        private static void BuildChildren(FeaturePermissionInfo parent, ILookup<string?, FeaturePermissionInfo> lookup)
        {
            parent.Children = lookup[parent.FeatureCode].ToList();
            foreach (var child in parent.Children)
            {
                BuildChildren(child, lookup);
            }
        }

        #endregion
    }
}
