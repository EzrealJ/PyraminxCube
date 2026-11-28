namespace PyraminxCube.Ideas.EntityFrameworkCore.Entities;

/// <summary>
/// 点子（个人灵感记录，软删除，按租户隔离）
/// </summary>
public class Idea
{
    /// <summary>
    /// 点子ID
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// 租户ID
    /// </summary>
    public long TenantId { get; set; }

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
    /// 状态：0-灵感 1-进行中 2-已实现 3-搁置
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// 是否删除（软删除）
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// 创建时间（UTC）
    /// </summary>
    public DateTime CreateTime { get; set; }

    /// <summary>
    /// 修改时间（UTC）
    /// </summary>
    public DateTime ModifyTime { get; set; }
}
