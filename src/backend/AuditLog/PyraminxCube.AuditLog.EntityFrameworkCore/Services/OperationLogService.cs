using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PyraminxCube.AuditLog.Core.Models;
using PyraminxCube.AuditLog.Core.Services;
using PyraminxCube.AuditLog.EntityFrameworkCore.Entities;

namespace PyraminxCube.AuditLog.EntityFrameworkCore.Services;

/// <summary>
/// 操作日志服务实现：审计写入失败仅记录错误，不阻断业务操作
/// </summary>
public class OperationLogService(
    AuditLogDbContext dbContext,
    ILogger<OperationLogService> logger) : IOperationLogService
{
    /// <inheritdoc />
    public async Task LogAsync(OperationLogEntry entry, long tenantId, CancellationToken cancellationToken = default)
    {
        try
        {
            dbContext.OperationLogs.Add(new Entities.OperationLog
            {
                TenantId = tenantId,
                UserId = entry.UserId,
                Username = entry.Username,
                Module = entry.Module,
                Action = entry.Action,
                TargetType = entry.TargetType,
                TargetId = entry.TargetId,
                TargetName = entry.TargetName,
                BeforeData = entry.BeforeData,
                AfterData = entry.AfterData,
                IpAddress = entry.IpAddress,
                UserAgent = entry.UserAgent,
                CreateTime = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "审计日志写入失败：模块 {Module} 动作 {Action} 目标 {TargetType}/{TargetId}",
                entry.Module, entry.Action, entry.TargetType, entry.TargetId);
        }
    }

    /// <inheritdoc />
    public async Task<OperationLogPage> GetPageAsync(OperationLogQuery query, CancellationToken cancellationToken = default)
    {
        var pageIndex = Math.Max(query.PageIndex, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var source = dbContext.OperationLogs.AsNoTracking()
            .Where(e => e.TenantId == query.TenantId);

        if (!string.IsNullOrEmpty(query.Module))
        {
            source = source.Where(e => e.Module == query.Module);
        }

        if (!string.IsNullOrEmpty(query.Action))
        {
            source = source.Where(e => e.Action == query.Action);
        }

        if (!string.IsNullOrEmpty(query.Username))
        {
            source = source.Where(e => e.Username.Contains(query.Username));
        }

        if (query.StartTime.HasValue)
        {
            source = source.Where(e => e.CreateTime >= query.StartTime.Value);
        }

        if (query.EndTime.HasValue)
        {
            source = source.Where(e => e.CreateTime <= query.EndTime.Value);
        }

        var totalCount = await source.LongCountAsync(cancellationToken);

        var items = await source
            .OrderByDescending(e => e.CreateTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new OperationLogListItem
            {
                Id = e.Id,
                UserId = e.UserId,
                Username = e.Username,
                Module = e.Module,
                Action = e.Action,
                TargetType = e.TargetType,
                TargetId = e.TargetId,
                TargetName = e.TargetName,
                IpAddress = e.IpAddress,
                CreateTime = e.CreateTime
            })
            .ToListAsync(cancellationToken);

        return new OperationLogPage { Items = items, TotalCount = totalCount };
    }

    /// <inheritdoc />
    public Task<OperationLogDetail?> GetDetailAsync(long tenantId, long id, CancellationToken cancellationToken = default)
        => dbContext.OperationLogs.AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.Id == id)
            .Select(e => new OperationLogDetail
            {
                Id = e.Id,
                UserId = e.UserId,
                Username = e.Username,
                Module = e.Module,
                Action = e.Action,
                TargetType = e.TargetType,
                TargetId = e.TargetId,
                TargetName = e.TargetName,
                BeforeData = e.BeforeData,
                AfterData = e.AfterData,
                IpAddress = e.IpAddress,
                UserAgent = e.UserAgent,
                CreateTime = e.CreateTime
            })
            .FirstOrDefaultAsync(cancellationToken);
}
