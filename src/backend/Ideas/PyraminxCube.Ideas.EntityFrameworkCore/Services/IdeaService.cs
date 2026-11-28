using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PyraminxCube.Ideas.Core.Models;
using PyraminxCube.Ideas.Core.Services;
using PyraminxCube.Ideas.EntityFrameworkCore.Entities;

namespace PyraminxCube.Ideas.EntityFrameworkCore.Services;

/// <summary>
/// 点子库服务实现
/// </summary>
public class IdeaService(IdeasDbContext dbContext, ILogger<IdeaService> logger) : IIdeaService
{
    /// <inheritdoc />
    public async Task<long> CreateAsync(CreateIdeaRequest request, long tenantId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var idea = new Idea
        {
            TenantId = tenantId,
            Title = request.Title.Trim(),
            Content = request.Content,
            Tags = request.Tags?.Trim(),
            Status = request.Status,
            CreateTime = now,
            ModifyTime = now
        };

        dbContext.Ideas.Add(idea);
        await dbContext.SaveChangesAsync(cancellationToken);
        return idea.Id;
    }

    /// <inheritdoc />
    public async Task UpdateAsync(UpdateIdeaRequest request, long tenantId, CancellationToken cancellationToken = default)
    {
        var idea = await dbContext.Ideas
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == request.Id && !i.IsDeleted,
                cancellationToken);

        if (idea == null)
        {
            throw new InvalidOperationException($"点子不存在 (ID: {request.Id})");
        }

        idea.Title = request.Title.Trim();
        idea.Content = request.Content;
        idea.Tags = request.Tags?.Trim();
        idea.Status = request.Status;
        idea.ModifyTime = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(long tenantId, long id, CancellationToken cancellationToken = default)
    {
        var idea = await dbContext.Ideas
            .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == id && !i.IsDeleted,
                cancellationToken);

        if (idea == null)
        {
            return;
        }

        idea.IsDeleted = true;
        idea.ModifyTime = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<IdeaDetail?> GetByIdAsync(long tenantId, long id, CancellationToken cancellationToken = default)
        => dbContext.Ideas.AsNoTracking()
            .Where(i => i.TenantId == tenantId && i.Id == id && !i.IsDeleted)
            .Select(i => new IdeaDetail
            {
                Id = i.Id,
                Title = i.Title,
                Content = i.Content,
                Tags = i.Tags,
                Status = i.Status,
                CreateTime = i.CreateTime,
                ModifyTime = i.ModifyTime
            })
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<IdeaPage> GetPagedListAsync(IdeaQuery query, CancellationToken cancellationToken = default)
    {
        var pageIndex = Math.Max(query.PageIndex, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var source = dbContext.Ideas.AsNoTracking()
            .Where(i => i.TenantId == query.TenantId && !i.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim();
            source = source.Where(i => i.Title.Contains(keyword) || i.Content.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(query.Tag))
        {
            var tag = query.Tag.Trim();
            source = source.Where(i => i.Tags != null && i.Tags.Contains(tag));
        }

        if (query.Status.HasValue)
        {
            source = source.Where(i => i.Status == query.Status.Value);
        }

        var totalCount = await source.LongCountAsync(cancellationToken);

        var items = await source
            .OrderByDescending(i => i.ModifyTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(i => new IdeaListItem
            {
                Id = i.Id,
                Title = i.Title,
                Tags = i.Tags,
                Status = i.Status,
                CreateTime = i.CreateTime,
                ModifyTime = i.ModifyTime
            })
            .ToListAsync(cancellationToken);

        logger.LogDebug("点子查询：租户 {TenantId} 条件 {Keyword}/{Tag}/{Status} 命中 {TotalCount}",
            query.TenantId, query.Keyword, query.Tag, query.Status, totalCount);

        return new IdeaPage { Items = items, TotalCount = totalCount };
    }
}
