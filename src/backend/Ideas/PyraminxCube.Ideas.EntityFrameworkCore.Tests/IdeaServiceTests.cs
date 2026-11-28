using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PyraminxCube.Ideas.Core.Models;
using PyraminxCube.Ideas.EntityFrameworkCore.Services;
using Xunit;

namespace PyraminxCube.Ideas.EntityFrameworkCore.Tests;

/// <summary>
/// 点子库服务测试（SQLite 内存库）
/// </summary>
public class IdeaServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly IdeasDbContext _dbContext;
    private readonly IdeaService _service;

    public IdeaServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<IdeasDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new IdeasDbContext(options);
        _dbContext.Database.EnsureCreated();

        _service = new IdeaService(_dbContext, NullLogger<IdeaService>.Instance);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    private static CreateIdeaRequest CreateRequest(
        string title = "积木化权限模块",
        string content = "用积木思路做 RBAC",
        string? tags = "dotnet,权限",
        int status = IdeaStatus.Spark)
        => new() { Title = title, Content = content, Tags = tags, Status = status };

    [Fact]
    public async Task 创建后可按详情查询()
    {
        var id = await _service.CreateAsync(CreateRequest(), tenantId: 1);

        var detail = await _service.GetByIdAsync(1, id);
        Assert.NotNull(detail);
        Assert.Equal("积木化权限模块", detail.Title);
        Assert.Equal("dotnet,权限", detail.Tags);
        Assert.Equal(IdeaStatus.Spark, detail.Status);
    }

    [Fact]
    public async Task 更新点子字段与状态()
    {
        var id = await _service.CreateAsync(CreateRequest(), 1);

        await _service.UpdateAsync(new UpdateIdeaRequest
        {
            Id = id,
            Title = "积木化权限模块（改）",
            Content = "更新后的内容",
            Tags = "dotnet",
            Status = IdeaStatus.InProgress
        }, 1);

        var detail = await _service.GetByIdAsync(1, id);
        Assert.NotNull(detail);
        Assert.Equal("积木化权限模块（改）", detail.Title);
        Assert.Equal(IdeaStatus.InProgress, detail.Status);
    }

    [Fact]
    public async Task 软删除后不可见()
    {
        var id = await _service.CreateAsync(CreateRequest(), 1);
        await _service.DeleteAsync(1, id);

        Assert.Null(await _service.GetByIdAsync(1, id));
        var page = await _service.GetPagedListAsync(new IdeaQuery { TenantId = 1 });
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public async Task 关键字与标签与状态筛选()
    {
        await _service.CreateAsync(CreateRequest(title: "缓存设计", content: "多级缓存", tags: "dotnet,缓存"), 1);
        await _service.CreateAsync(CreateRequest(title: "点子应用", content: "idea 管理", tags: "产品"), 1);
        await _service.CreateAsync(CreateRequest(title: "已实现的缓存想法", content: "done", tags: "缓存", status: IdeaStatus.Done), 1);

        var byKeyword = await _service.GetPagedListAsync(new IdeaQuery { TenantId = 1, Keyword = "缓存" });
        var byTag = await _service.GetPagedListAsync(new IdeaQuery { TenantId = 1, Tag = "产品" });
        var byStatus = await _service.GetPagedListAsync(new IdeaQuery { TenantId = 1, Status = IdeaStatus.Done });

        Assert.Equal(2, byKeyword.TotalCount);
        Assert.Equal(1, byTag.TotalCount);
        Assert.Equal(1, byStatus.TotalCount);
    }

    [Fact]
    public async Task 多租户隔离()
    {
        var id1 = await _service.CreateAsync(CreateRequest(), tenantId: 1);
        await _service.CreateAsync(CreateRequest(), tenantId: 2);

        var tenant1 = await _service.GetPagedListAsync(new IdeaQuery { TenantId = 1 });
        Assert.Equal(1, tenant1.TotalCount);
        Assert.Null(await _service.GetByIdAsync(2, id1));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.UpdateAsync(new UpdateIdeaRequest { Id = id1, Title = "x", Content = "y", Status = 0 }, 2));
    }

    [Fact]
    public async Task 分页按修改时间倒序()
    {
        for (var i = 0; i < 3; i++)
        {
            await _service.CreateAsync(CreateRequest(title: $"点子{i}"), 1);
        }

        var page = await _service.GetPagedListAsync(new IdeaQuery { TenantId = 1, PageSize = 2 });

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.True(page.Items[0].ModifyTime >= page.Items[1].ModifyTime);
    }
}
