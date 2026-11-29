using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PyraminxCube.Todos.Core.Models;
using PyraminxCube.Todos.EntityFrameworkCore.Services;
using Xunit;

namespace PyraminxCube.Todos.EntityFrameworkCore.Tests;

/// <summary>
/// 待办服务测试（SQLite 内存库）
/// </summary>
public class TodoServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly TodosDbContext _dbContext;
    private readonly TodoService _service;

    public TodoServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<TodosDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new TodosDbContext(options);
        _dbContext.Database.EnsureCreated();

        _service = new TodoService(_dbContext);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    private static CreateTodoRequest CreateRequest(
        string title = "写周报",
        int priority = TodoPriority.Medium,
        DateTime? dueAt = null)
        => new() { Title = title, Priority = priority, DueAt = dueAt };

    [Fact]
    public async Task 创建后默认待办状态()
    {
        var id = await _service.CreateAsync(CreateRequest(), 1);

        var page = await _service.GetPagedListAsync(new TodoQuery { TenantId = 1 });
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(TodoStatus.Pending, page.Items[0].Status);
        Assert.Equal(TodoPriority.Medium, page.Items[0].Priority);
        Assert.False(page.Items[0].IsOverdue);
    }

    [Fact]
    public async Task 完成与重开流转()
    {
        var id = await _service.CreateAsync(CreateRequest(), 1);

        await _service.CompleteAsync(1, id);
        var done = await _service.GetPagedListAsync(new TodoQuery { TenantId = 1, Status = TodoStatus.Completed });
        Assert.Equal(1, done.TotalCount);
        Assert.NotNull(done.Items[0].CompletedAt);

        await _service.ReopenAsync(1, id);
        var pending = await _service.GetPagedListAsync(new TodoQuery { TenantId = 1, Status = TodoStatus.Pending });
        Assert.Equal(1, pending.TotalCount);
        Assert.Null(pending.Items[0].CompletedAt);
    }

    [Fact]
    public async Task 逾期筛选与标记()
    {
        // 已过期(三天前到期)
        await _service.CreateAsync(CreateRequest(title: "过期任务", dueAt: DateTime.UtcNow.AddDays(-3)), 1);
        // 未到期(三天后)
        await _service.CreateAsync(CreateRequest(title: "未来任务", dueAt: DateTime.UtcNow.AddDays(3)), 1);

        var overdue = await _service.GetPagedListAsync(new TodoQuery { TenantId = 1, OverdueOnly = true });
        Assert.Equal(1, overdue.TotalCount);
        Assert.Equal("过期任务", overdue.Items[0].Title);
        Assert.True(overdue.Items[0].IsOverdue);
    }

    [Fact]
    public async Task 已完成任务不算逾期()
    {
        var id = await _service.CreateAsync(CreateRequest(title: "迟到的完成", dueAt: DateTime.UtcNow.AddDays(-1)), 1);
        await _service.CompleteAsync(1, id);

        var overdue = await _service.GetPagedListAsync(new TodoQuery { TenantId = 1, OverdueOnly = true });
        Assert.Equal(0, overdue.TotalCount);
    }

    [Fact]
    public async Task 排序未完成优先且高优先在前()
    {
        await _service.CreateAsync(CreateRequest(title: "已完成", priority: TodoPriority.High), 1);
        await _service.CompleteAsync(1, (await _service.GetPagedListAsync(new TodoQuery { TenantId = 1 })).Items[0].Id);
        await _service.CreateAsync(CreateRequest(title: "低优先", priority: TodoPriority.Low), 1);
        await _service.CreateAsync(CreateRequest(title: "高优先", priority: TodoPriority.High), 1);

        var page = await _service.GetPagedListAsync(new TodoQuery { TenantId = 1 });
        Assert.Equal(3, page.TotalCount);
        Assert.Equal("高优先", page.Items[0].Title);
        Assert.Equal("低优先", page.Items[1].Title);
        Assert.Equal("已完成", page.Items[2].Title);
    }

    [Fact]
    public async Task 软删除与多租户隔离()
    {
        var id = await _service.CreateAsync(CreateRequest(), 1);
        await _service.CreateAsync(CreateRequest(), 2);

        await _service.DeleteAsync(1, id);

        var tenant1 = await _service.GetPagedListAsync(new TodoQuery { TenantId = 1 });
        var tenant2 = await _service.GetPagedListAsync(new TodoQuery { TenantId = 2 });
        Assert.Equal(0, tenant1.TotalCount);
        Assert.Equal(1, tenant2.TotalCount);

        // 删除后再完成 = 不存在
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CompleteAsync(1, id));
    }
}
