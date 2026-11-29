using Microsoft.EntityFrameworkCore;
using PyraminxCube.Todos.Core.Models;
using PyraminxCube.Todos.Core.Services;
using PyraminxCube.Todos.EntityFrameworkCore.Entities;

namespace PyraminxCube.Todos.EntityFrameworkCore.Services;

/// <summary>
/// 待办服务实现
/// </summary>
public class TodoService(TodosDbContext dbContext) : ITodoService
{
    /// <inheritdoc />
    public async Task<long> CreateAsync(CreateTodoRequest request, long tenantId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var todo = new Todo
        {
            TenantId = tenantId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Status = TodoStatus.Pending,
            Priority = request.Priority,
            DueAt = request.DueAt,
            CreateTime = now,
            ModifyTime = now
        };

        dbContext.Todos.Add(todo);
        await dbContext.SaveChangesAsync(cancellationToken);
        return todo.Id;
    }

    /// <inheritdoc />
    public async Task UpdateAsync(UpdateTodoRequest request, long tenantId, CancellationToken cancellationToken = default)
    {
        var todo = await FindAsync(tenantId, request.Id, cancellationToken);
        if (todo == null)
        {
            throw new InvalidOperationException($"待办不存在 (ID: {request.Id})");
        }

        var statusChangedToCompleted =
            request.Status == TodoStatus.Completed && todo.Status != TodoStatus.Completed;

        todo.Title = request.Title.Trim();
        todo.Description = request.Description?.Trim();
        todo.Priority = request.Priority;
        todo.DueAt = request.DueAt;
        todo.Status = request.Status;
        todo.CompletedAt = statusChangedToCompleted ? DateTime.UtcNow : todo.CompletedAt;
        todo.ModifyTime = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task CompleteAsync(long tenantId, long id, CancellationToken cancellationToken = default)
    {
        var todo = await FindAsync(tenantId, id, cancellationToken);
        if (todo == null)
        {
            throw new InvalidOperationException($"待办不存在 (ID: {id})");
        }

        todo.Status = TodoStatus.Completed;
        todo.CompletedAt = DateTime.UtcNow;
        todo.ModifyTime = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task ReopenAsync(long tenantId, long id, CancellationToken cancellationToken = default)
    {
        var todo = await FindAsync(tenantId, id, cancellationToken);
        if (todo == null)
        {
            throw new InvalidOperationException($"待办不存在 (ID: {id})");
        }

        todo.Status = TodoStatus.Pending;
        todo.CompletedAt = null;
        todo.ModifyTime = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(long tenantId, long id, CancellationToken cancellationToken = default)
    {
        var todo = await FindAsync(tenantId, id, cancellationToken);
        if (todo == null)
        {
            return;
        }

        todo.IsDeleted = true;
        todo.ModifyTime = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TodoPage> GetPagedListAsync(TodoQuery query, CancellationToken cancellationToken = default)
    {
        var pageIndex = Math.Max(query.PageIndex, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var now = DateTime.UtcNow;

        var source = dbContext.Todos.AsNoTracking()
            .Where(t => t.TenantId == query.TenantId && !t.IsDeleted);

        if (query.Status.HasValue)
        {
            source = source.Where(t => t.Status == query.Status.Value);
        }

        if (query.Priority.HasValue)
        {
            source = source.Where(t => t.Priority == query.Priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim();
            source = source.Where(t => t.Title.Contains(keyword) || (t.Description != null && t.Description.Contains(keyword)));
        }

        if (query.OverdueOnly)
        {
            // 逾期：未完成/未取消 且 到期时间已过
            source = source.Where(t => t.Status != TodoStatus.Completed
                && t.Status != TodoStatus.Cancelled
                && t.DueAt != null && t.DueAt < now);
        }

        var totalCount = await source.LongCountAsync(cancellationToken);

        // 排序：未完成优先 → 优先级降 → 到期时间升 → 修改时间降
        var items = await source
            .OrderBy(t => t.Status == TodoStatus.Completed || t.Status == TodoStatus.Cancelled)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.DueAt)
            .ThenByDescending(t => t.ModifyTime)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TodoListItem
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                DueAt = t.DueAt,
                IsOverdue = t.Status != TodoStatus.Completed
                    && t.Status != TodoStatus.Cancelled
                    && t.DueAt != null && t.DueAt < now,
                CompletedAt = t.CompletedAt,
                CreateTime = t.CreateTime
            })
            .ToListAsync(cancellationToken);

        return new TodoPage { Items = items, TotalCount = totalCount };
    }

    private Task<Todo?> FindAsync(long tenantId, long id, CancellationToken cancellationToken)
        => dbContext.Todos
            .FirstOrDefaultAsync(t => t.TenantId == tenantId && t.Id == id && !t.IsDeleted, cancellationToken);
}
