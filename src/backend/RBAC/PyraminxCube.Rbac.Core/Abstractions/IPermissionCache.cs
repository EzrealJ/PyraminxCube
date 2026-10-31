using PyraminxCube.Rbac.Core.Models;

namespace PyraminxCube.Rbac.Core.Abstractions
{
    /// <summary>
    /// 权限缓存读取结果：命中值 + 读取时使用的租户代数
    /// </summary>
    public sealed class PermissionCacheLookup
    {
        /// <summary>
        /// 命中的用户权限；未命中时为 null
        /// </summary>
        public UserPermissions? Permissions { get; init; }

        /// <summary>
        /// 本次读取拼接缓存键使用的租户代数；回填缓存（SetAsync）时必须沿用，
        /// 防止"读 miss → 失效升代 → 旧数据写入新代键"的竞态
        /// </summary>
        public long Generation { get; init; }

        /// <summary>
        /// 是否命中缓存
        /// </summary>
        public bool IsHit => Permissions != null;
    }

    /// <summary>
    /// 权限缓存接口
    /// </summary>
    public interface IPermissionCache
    {
        /// <summary>
        /// 获取用户权限缓存，同时返回读取时使用的租户代数
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="tenantId">租户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>读取结果（命中权限 + 代数）；未命中时 Permissions 为 null 但 Generation 仍有效</returns>
        Task<PermissionCacheLookup> GetAsync(long userId, long tenantId, CancellationToken cancellationToken = default);

        /// <summary>
        /// 设置用户权限缓存。
        /// <para>必须传入 GetAsync 返回的代数：若写入前租户代数已被失效操作抬升，
        /// 数据只会落入已废弃的旧代键（后续读取使用新代数，永远不会读到），从而避免过期数据污染新代数缓存。</para>
        /// </summary>
        /// <param name="permissions">用户权限信息</param>
        /// <param name="generation">GetAsync 返回的租户代数（沿用读取时的代数，不重新读取）</param>
        /// <param name="expiration">过期时间</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task SetAsync(UserPermissions permissions, long generation, TimeSpan? expiration = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// 移除用户权限缓存
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="tenantId">租户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task RemoveAsync(long userId, long tenantId, CancellationToken cancellationToken = default);

        /// <summary>
        /// 移除指定租户的所有用户权限缓存
        /// </summary>
        /// <param name="tenantId">租户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        Task RemoveByTenantAsync(long tenantId, CancellationToken cancellationToken = default);

        /// <summary>
        /// 移除所有权限缓存
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        Task RemoveAllAsync(CancellationToken cancellationToken = default);
    }
}
