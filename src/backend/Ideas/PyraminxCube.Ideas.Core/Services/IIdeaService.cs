using PyraminxCube.Ideas.Core.Models;

namespace PyraminxCube.Ideas.Core.Services;

/// <summary>
/// 点子库服务契约：个人点子的记录、检索与状态流转
/// </summary>
public interface IIdeaService
{
    /// <summary>
    /// 创建点子
    /// </summary>
    /// <param name="request">创建请求</param>
    /// <param name="tenantId">租户ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task<long> CreateAsync(CreateIdeaRequest request, long tenantId, CancellationToken cancellationToken = default);

    /// <summary>
    /// 更新点子
    /// </summary>
    /// <param name="request">更新请求</param>
    /// <param name="tenantId">租户ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task UpdateAsync(UpdateIdeaRequest request, long tenantId, CancellationToken cancellationToken = default);

    /// <summary>
    /// 删除点子（软删除）
    /// </summary>
    /// <param name="tenantId">租户ID</param>
    /// <param name="id">点子ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task DeleteAsync(long tenantId, long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取点子详情
    /// </summary>
    /// <param name="tenantId">租户ID</param>
    /// <param name="id">点子ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task<IdeaDetail?> GetByIdAsync(long tenantId, long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询点子（关键字 / 标签 / 状态筛选）
    /// </summary>
    /// <param name="query">查询条件（含租户ID）</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task<IdeaPage> GetPagedListAsync(IdeaQuery query, CancellationToken cancellationToken = default);
}
