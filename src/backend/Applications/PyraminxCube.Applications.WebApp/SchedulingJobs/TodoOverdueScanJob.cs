using PyraminxCube.Scheduling;
using PyraminxCube.Todos.Core.Models;
using PyraminxCube.Todos.Core.Services;

namespace PyraminxCube.Applications.WebApp.SchedulingJobs;

/// <summary>
/// 待办逾期扫描任务：统计逾期未完成的待办并记录日志（通知渠道接入后在此推送提醒）
/// </summary>
public class TodoOverdueScanJob(ITodoService todoService, ILogger<TodoOverdueScanJob> logger) : IScheduledJob
{
    public string Name => "TodoOverdueScan";

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var page = await todoService.GetPagedListAsync(
            new TodoQuery { TenantId = 1, OverdueOnly = true, PageSize = 100 },
            cancellationToken);

        if (page.TotalCount > 0)
        {
            // 通知渠道（邮件 / Webhook / 管理端角标推送）接入后在此触发提醒
            logger.LogWarning("待办逾期扫描：{Count} 个任务已逾期——{Titles}",
                page.TotalCount,
                string.Join("、", page.Items.Take(5).Select(i => i.Title)));
        }
        else
        {
            logger.LogDebug("待办逾期扫描：无逾期任务");
        }
    }
}
