using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.EntityFrameworkCore.Services;
using Xunit;

namespace PyraminxCube.Applications.WebApp.Tests;

/// <summary>
/// 权限缓存代数语义单元测试（内存模式）：
/// 关键场景是"读 miss → 数据库回源 → 失效升代 → 回填"的竞态——
/// 回填必须沿用读取时的代数写入旧代键，使过期数据天然不可见，而不是写入新代键污染缓存。
/// </summary>
/// <remarks>
/// PermissionCache 的内存后备实现使用进程级静态字典，这里使用独立租户ID（987654）避免与其他测试的缓存键冲突。
/// </remarks>
public class PermissionCacheGenerationTests
{
    /// <summary>
    /// 与其他测试类隔离的租户ID（种子租户为 1，测试类创建的租户数据均不使用该值）
    /// </summary>
    private const long IsolatedTenantId = 987654;

    /// <summary>
    /// 回填与失效升代并发时：SetAsync 沿用 GetAsync 返回的代数，
    /// 旧数据落入废弃旧代键，随后的读取（新代数）必须 miss，不得读到过期权限
    /// </summary>
    [Fact]
    public async Task SetAsync_WithStaleGeneration_InvisibleAfterTenantInvalidation()
    {
        var cache = new PermissionCache(distributedCache: null);
        var userId = 501L;

        // 1. 读 miss：取得读取时的代数（默认代数 1）
        var miss = await cache.GetAsync(userId, IsolatedTenantId);
        Assert.False(miss.IsHit);
        Assert.Equal(1, miss.Generation);

        // 2. 模拟竞态窗口内发生的按租户失效：代数升到 2
        await cache.RemoveByTenantAsync(IsolatedTenantId);

        // 3. 用旧代数回填（调用方遵循 GetAsync 返回的代数；数据库读到的是失效前的旧权限）
        var stale = new UserPermissions
        {
            UserId = userId,
            TenantId = IsolatedTenantId,
            ApiPermissions = ["rbac:stale:permission"]
        };
        await cache.SetAsync(stale, miss.Generation);

        // 4. 失效后的读取必须 miss：旧代键下的数据不可见，下一次请求回源数据库拿新权限
        var afterInvalidation = await cache.GetAsync(userId, IsolatedTenantId);
        Assert.False(afterInvalidation.IsHit);
        Assert.Equal(2, afterInvalidation.Generation);
    }

    /// <summary>
    /// 无并发失效时：Get miss → 用同代数 Set → Get 命中，正常缓存路径不受影响
    /// </summary>
    [Fact]
    public async Task SetAsync_WithCurrentGeneration_CacheHitOnNextGet()
    {
        var cache = new PermissionCache(distributedCache: null);
        var userId = 502L;

        var miss = await cache.GetAsync(userId, IsolatedTenantId);
        Assert.False(miss.IsHit);

        var permissions = new UserPermissions
        {
            UserId = userId,
            TenantId = IsolatedTenantId,
            ApiPermissions = ["rbac:users:list"]
        };
        await cache.SetAsync(permissions, miss.Generation);

        var hit = await cache.GetAsync(userId, IsolatedTenantId);
        Assert.True(hit.IsHit);
        Assert.NotNull(hit.Permissions);
        Assert.Contains("rbac:users:list", hit.Permissions.ApiPermissions);
    }

    /// <summary>
    /// RemoveAsync 按当前代数移除后：同代读取 miss；gen 语义（键格式与失效升代）保持不变
    /// </summary>
    [Fact]
    public async Task RemoveAsync_InvalidatesCurrentUserGenerationKey()
    {
        var cache = new PermissionCache(distributedCache: null);
        var userId = 503L;

        var miss = await cache.GetAsync(userId, IsolatedTenantId);
        var permissions = new UserPermissions { UserId = userId, TenantId = IsolatedTenantId };
        await cache.SetAsync(permissions, miss.Generation);

        await cache.RemoveAsync(userId, IsolatedTenantId);

        var afterRemove = await cache.GetAsync(userId, IsolatedTenantId);
        Assert.False(afterRemove.IsHit);
        Assert.Equal(miss.Generation, afterRemove.Generation);
    }
}
