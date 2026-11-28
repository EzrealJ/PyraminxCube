namespace PyraminxCube.Ideas.Core.Models;

/// <summary>
/// 点子状态常量
/// </summary>
public static class IdeaStatus
{
    /// <summary>灵感（默认）</summary>
    public const int Spark = 0;

    /// <summary>进行中</summary>
    public const int InProgress = 1;

    /// <summary>已实现</summary>
    public const int Done = 2;

    /// <summary>搁置</summary>
    public const int Shelve = 3;
}

/// <summary>
/// 创建点子请求
/// </summary>
public class CreateIdeaRequest
{
    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 内容（Markdown）
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// 标签（逗号分隔）
    /// </summary>
    public string? Tags { get; set; }

    /// <summary>
    /// 状态（默认灵感）
    /// </summary>
    public int Status { get; set; } = IdeaStatus.Spark;
}

/// <summary>
/// 更新点子请求
/// </summary>
public class UpdateIdeaRequest
{
    /// <summary>
    /// 点子ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 内容（Markdown）
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// 标签（逗号分隔）
    /// </summary>
    public string? Tags { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int Status { get; set; }
}

/// <summary>
/// 点子查询条件
/// </summary>
public class IdeaQuery
{
    /// <summary>
    /// 租户ID（隔离参数，必填）
    /// </summary>
    public long TenantId { get; set; }

    /// <summary>
    /// 关键字（标题/内容包含匹配）
    /// </summary>
    public string? Keyword { get; set; }

    /// <summary>
    /// 标签（包含匹配）
    /// </summary>
    public string? Tag { get; set; }

    /// <summary>
    /// 状态（null = 全部）
    /// </summary>
    public int? Status { get; set; }

    /// <summary>
    /// 页码（从 1 开始）
    /// </summary>
    public int PageIndex { get; set; } = 1;

    /// <summary>
    /// 每页条数（1-100）
    /// </summary>
    public int PageSize { get; set; } = 20;
}

/// <summary>
/// 点子列表项
/// </summary>
public class IdeaListItem
{
    /// <summary>
    /// 点子ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// 标签（逗号分隔）
    /// </summary>
    public string? Tags { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 创建时间（UTC）
    /// </summary>
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 修改时间（UTC）
    /// </summary>
    public DateTime ModifyTime { get; set; }
}

/// <summary>
/// 点子详情（列表项 + 内容）
/// </summary>
public class IdeaDetail : IdeaListItem
{
    /// <summary>
    /// 内容（Markdown）
    /// </summary>
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// 点子分页结果
/// </summary>
public class IdeaPage
{
    /// <summary>
    /// 当前页数据
    /// </summary>
    public List<IdeaListItem> Items { get; set; } = [];

    /// <summary>
    /// 总记录数
    /// </summary>
    public long TotalCount { get; set; }
}
