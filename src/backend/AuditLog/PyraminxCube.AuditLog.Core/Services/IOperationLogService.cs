using PyraminxCube.AuditLog.Core.Models;

namespace PyraminxCube.AuditLog.Core.Services;

/// <summary>
/// 操作日志服务契约：审计写入与查询。
/// 日志写入失败不应阻断业务操作，实现方需自行保证容错。
/// </summary>
public interface IOperationLogService
{
    /// <summary>
    /// 记录一条操作日志
    /// </summary>
    /// <param name="entry">日志条目</param>
    /// <param name="tenantId">租户ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task LogAsync(OperationLogEntry entry, long tenantId, CancellationToken cancellationToken = default);

    /// <summary>
    /// 分页查询操作日志
    /// </summary>
    /// <param name="query">查询条件（含租户ID）</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task<OperationLogPage> GetPageAsync(OperationLogQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// 获取操作日志详情
    /// </summary>
    /// <param name="tenantId">租户ID</param>
    /// <param name="id">日志ID</param>
    /// <param name="cancellationToken">取消令牌</param>
    Task<OperationLogDetail?> GetDetailAsync(long tenantId, long id, CancellationToken cancellationToken = default);
}
