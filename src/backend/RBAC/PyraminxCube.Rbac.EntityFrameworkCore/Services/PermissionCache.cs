using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using PyraminxCube.Rbac.Core.Abstractions;
using PyraminxCube.Rbac.Core.Models;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Services
{
    /// <summary>
    /// 权限缓存实现（支持分布式缓存和内存缓存）
    /// </summary>
    /// <remarks>
    /// 缓存键格式：rbac:permissions:{tenantId}:{gen}:{userId}，其中 gen 为租户代数（generation）。
    /// 按租户失效时将代数 +1 写回，旧代数下的所有缓存键即刻失效，无需 SCAN/Lua 遍历删除。
    /// </remarks>
    public class PermissionCache : IPermissionCache
    {
        private readonly IDistributedCache? _distributedCache;
        private readonly TimeSpan _defaultExpiration = TimeSpan.FromMinutes(30);

        // 内存缓存后备方案
        private static readonly ConcurrentDictionary<string, CacheEntry> _memoryCache = new();

        // 内存模式下的租户代数表（租户ID -> 代数），未记录时使用默认代数
        private static readonly ConcurrentDictionary<long, long> _tenantGenerations = new();

        private const string CacheKeyPrefix = "rbac:permissions:";

        // 代数键片段，完整格式：rbac:permissions:gen:{tenantId}
        private const string GenerationKeySegment = "gen:";

        // 默认代数
        private const long DefaultGeneration = 1;

        public PermissionCache(IDistributedCache? distributedCache = null)
        {
            _distributedCache = distributedCache;
        }

        public async Task<PermissionCacheLookup> GetAsync(long userId, long tenantId, CancellationToken cancellationToken = default)
        {
            var generation = await GetGenerationAsync(tenantId, cancellationToken);
            var key = GetCacheKey(userId, tenantId, generation);

            UserPermissions? hit = null;

            // 优先使用分布式缓存
            if (_distributedCache != null)
            {
                var bytes = await _distributedCache.GetAsync(key, cancellationToken);
                if (bytes != null)
                {
                    hit = JsonSerializer.Deserialize<UserPermissions>(bytes);
                }
            }
            else
            {
                // 使用内存缓存
                if (_memoryCache.TryGetValue(key, out var entry))
                {
                    if (entry.ExpiresAt > DateTimeOffset.UtcNow)
                    {
                        hit = entry.Value;
                    }
                    else
                    {
                        _memoryCache.TryRemove(key, out _);
                    }
                }
            }

            // 返回读取时的代数：调用方回填缓存（SetAsync）必须沿用该代数，
            // 若期间失效操作已升代，旧数据只会写入废弃的旧代键，不会污染新代数缓存
            return new PermissionCacheLookup { Permissions = hit, Generation = generation };
        }

        public async Task SetAsync(UserPermissions permissions, long generation, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
        {
            // 沿用调用方传入的（GetAsync 时的）代数拼键，绝不重新读取代数：
            // 回填与失效升代并发时，本次写入只会命中已废弃的旧代键，读取方永远使用新代数，读不到旧数据
            var key = GetCacheKey(permissions.UserId, permissions.TenantId, generation);
            var exp = expiration ?? _defaultExpiration;

            // 优先使用分布式缓存
            if (_distributedCache != null)
            {
                var bytes = JsonSerializer.SerializeToUtf8Bytes(permissions);
                await _distributedCache.SetAsync(key, bytes, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = exp
                }, cancellationToken);
                return;
            }

            // 使用内存缓存
            _memoryCache[key] = new CacheEntry
            {
                Value = permissions,
                ExpiresAt = DateTimeOffset.UtcNow.Add(exp)
            };
        }

        public async Task RemoveAsync(long userId, long tenantId, CancellationToken cancellationToken = default)
        {
            var generation = await GetGenerationAsync(tenantId, cancellationToken);
            var key = GetCacheKey(userId, tenantId, generation);

            if (_distributedCache != null)
            {
                await _distributedCache.RemoveAsync(key, cancellationToken);
                return;
            }

            _memoryCache.TryRemove(key, out _);
        }

        public async Task RemoveByTenantAsync(long tenantId, CancellationToken cancellationToken = default)
        {
            if (_distributedCache != null)
            {
                // 代数 +1 后覆盖写回：旧代数下的所有缓存键即刻失效，
                // 后续读写会自动拼接新代数的键（未命中→回源数据库），无需 SCAN 遍历删除。
                // 代数键不设置过期时间，避免代数回退导致旧键"复活"。
                var currentGeneration = await GetGenerationAsync(tenantId, cancellationToken);
                var newGeneration = currentGeneration + 1;
                var generationBytes = Encoding.UTF8.GetBytes(newGeneration.ToString(CultureInfo.InvariantCulture));
                await _distributedCache.SetAsync(GetGenerationKey(tenantId), generationBytes, cancellationToken);
                return;
            }

            // 内存模式：前缀清理 + 代数递增双保险
            var prefix = $"{CacheKeyPrefix}{tenantId}:";
            var keysToRemove = _memoryCache.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList();
            foreach (var key in keysToRemove)
            {
                _memoryCache.TryRemove(key, out _);
            }

            // 无记录时视为默认代数 1，递增后为 2
            _tenantGenerations.AddOrUpdate(tenantId, DefaultGeneration + 1, (_, current) => current + 1);
        }

        public async Task RemoveAllAsync(CancellationToken cancellationToken = default)
        {
            if (_distributedCache != null)
            {
                // 分布式缓存无法高效枚举全部键（需要 SCAN/KEYS，代价高且可能阻塞），
                // 分布式模式请按租户刷新（RemoveByTenantAsync），此处维持现状不抛异常
                await Task.CompletedTask;
                return;
            }

            // 内存模式：清空缓存与代数表（代数回退到默认值 1）
            _memoryCache.Clear();
            _tenantGenerations.Clear();
        }

        /// <summary>
        /// 读取指定租户的代数：内存模式读静态代数表，分布式模式读代数缓存键（UTF8 数字字符串，不存在默认 1）
        /// </summary>
        /// <param name="tenantId">租户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>当前代数</returns>
        private async Task<long> GetGenerationAsync(long tenantId, CancellationToken cancellationToken)
        {
            if (_distributedCache != null)
            {
                var bytes = await _distributedCache.GetAsync(GetGenerationKey(tenantId), cancellationToken);
                if (bytes != null
                    && long.TryParse(Encoding.UTF8.GetString(bytes), NumberStyles.Integer, CultureInfo.InvariantCulture, out var generation)
                    && generation > 0)
                {
                    return generation;
                }

                return DefaultGeneration;
            }

            return _tenantGenerations.GetOrAdd(tenantId, _ => DefaultGeneration);
        }

        private static string GetCacheKey(long userId, long tenantId, long generation)
            => $"{CacheKeyPrefix}{tenantId}:{generation}:{userId}";

        private static string GetGenerationKey(long tenantId) => $"{CacheKeyPrefix}{GenerationKeySegment}{tenantId}";

        private class CacheEntry
        {
            public UserPermissions Value { get; set; } = null!;

            public DateTimeOffset ExpiresAt { get; set; }
        }
    }
}
