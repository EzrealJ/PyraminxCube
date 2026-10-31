namespace PyraminxCube.Applications.WebApp.Common;

/// <summary>
/// 已认证但无权访问目标资源时抛出（如 X-Tenant-Id 与令牌租户不一致的跨租户访问），
/// 由全局异常中间件映射为 HTTP 403
/// </summary>
public class ForbiddenException : Exception
{
    /// <summary>
    /// 以指定错误消息构造禁止访问异常
    /// </summary>
    /// <param name="message">错误消息</param>
    public ForbiddenException(string message) : base(message)
    {
    }
}
