using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PyraminxCube.AuditLog.Core.Models;
using PyraminxCube.AuditLog.EntityFrameworkCore.Extensions;
using PyraminxCube.AuditLog.EntityFrameworkCore.Services;
using Xunit;

namespace PyraminxCube.AuditLog.EntityFrameworkCore.Tests;

/// <summary>
/// 操作日志服务测试（SQLite 内存库）
/// </summary>
public class OperationLogServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AuditLogDbContext _dbContext;
    private readonly OperationLogService _service;

    public OperationLogServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AuditLogDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new AuditLogDbContext(options);
        _dbContext.Database.EnsureCreated();

        _service = new OperationLogService(_dbContext, NullLogger<OperationLogService>.Instance);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    private static OperationLogEntry Entry(
        string module = "USER", string action = "CREATE",
        long userId = 1, string username = "admin",
        string? before = null, string? after = "{\"id\":2}")
        => new()
        {
            UserId = userId,
            Username = username,
            Module = module,
            Action = action,
            TargetType = module,
            TargetId = 2,
            TargetName = "target",
            BeforeData = before,
            AfterData = after,
            IpAddress = "127.0.0.1",
            UserAgent = "test-agent"
        };

    [Fact]
    public async Task 写入后可查询到详情()
    {
        await _service.LogAsync(Entry(after: "{\"nickname\":\"x\"}"), tenantId: 1);

        var page = await _service.GetPageAsync(new OperationLogQuery { TenantId = 1 });

        Assert.Equal(1, page.TotalCount);
        var detail = await _service.GetDetailAsync(1, page.Items[0].Id);
        Assert.NotNull(detail);
        Assert.Equal("USER", detail.Module);
        Assert.Equal("CREATE", detail.Action);
        Assert.Equal("{\"nickname\":\"x\"}", detail.AfterData);
        Assert.Equal("test-agent", detail.UserAgent);
    }

    [Fact]
    public async Task 分页按时间倒序()
    {
        await _service.LogAsync(Entry(), 1);
        await _service.LogAsync(Entry(), 1);
        await _service.LogAsync(Entry(), 1);

        var page = await _service.GetPageAsync(new OperationLogQuery { TenantId = 1, PageSize = 2 });

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.True(page.Items[0].CreateTime >= page.Items[1].CreateTime);
    }

    [Fact]
    public async Task 模块与动作与用户名筛选()
    {
        await _service.LogAsync(Entry(module: "USER", action: "CREATE", username: "admin"), 1);
        await _service.LogAsync(Entry(module: "ROLE", action: "UPDATE", username: "ops"), 1);

        var byModule = await _service.GetPageAsync(new OperationLogQuery { TenantId = 1, Module = "ROLE" });
        var byAction = await _service.GetPageAsync(new OperationLogQuery { TenantId = 1, Action = "CREATE" });
        var byUser = await _service.GetPageAsync(new OperationLogQuery { TenantId = 1, Username = "op" });

        Assert.Equal(1, byModule.TotalCount);
        Assert.Equal("ROLE", byModule.Items[0].Module);
        Assert.Equal(1, byAction.TotalCount);
        Assert.Equal(1, byUser.TotalCount);
        Assert.Equal("ops", byUser.Items[0].Username);
    }

    [Fact]
    public async Task 时间范围筛选()
    {
        await _service.LogAsync(Entry(), 1);

        var hit = await _service.GetPageAsync(new OperationLogQuery
        {
            TenantId = 1,
            StartTime = DateTime.UtcNow.AddMinutes(-1),
            EndTime = DateTime.UtcNow.AddMinutes(1)
        });
        var miss = await _service.GetPageAsync(new OperationLogQuery
        {
            TenantId = 1,
            StartTime = DateTime.UtcNow.AddDays(-7),
            EndTime = DateTime.UtcNow.AddDays(-6)
        });

        Assert.Equal(1, hit.TotalCount);
        Assert.Equal(0, miss.TotalCount);
    }

    [Fact]
    public async Task 分页参数归一化()
    {
        for (var i = 0; i < 3; i++)
        {
            await _service.LogAsync(Entry(), 1);
        }

        // PageIndex=0 → 1；PageSize=500 → 100（此处 3 条，取全部）
        var page = await _service.GetPageAsync(new OperationLogQuery { TenantId = 1, PageIndex = 0, PageSize = 500 });

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(3, page.Items.Count);

        var second = await _service.GetPageAsync(new OperationLogQuery { TenantId = 1, PageIndex = 2, PageSize = 2 });
        Assert.Single(second.Items);
    }

    [Fact]
    public async Task 多租户隔离()
    {
        await _service.LogAsync(Entry(), tenantId: 1);
        await _service.LogAsync(Entry(), tenantId: 2);

        var tenant1 = await _service.GetPageAsync(new OperationLogQuery { TenantId = 1 });
        var tenant2 = await _service.GetPageAsync(new OperationLogQuery { TenantId = 2 });
        var detail = await _service.GetDetailAsync(2, tenant1.Items[0].Id);

        Assert.Equal(1, tenant1.TotalCount);
        Assert.Equal(1, tenant2.TotalCount);
        Assert.NotEqual(tenant1.Items[0].Id, tenant2.Items[0].Id);
        Assert.Null(detail); // 租户2查不到租户1的详情
    }

    [Fact]
    public async Task 写入失败不阻断业务()
    {
        _dbContext.Dispose();

        // DbContext 已释放：LogAsync 应吞掉异常而不是抛出
        var ex = await Record.ExceptionAsync(() => _service.LogAsync(Entry(), 1));
        Assert.Null(ex);
    }
}
