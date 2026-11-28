using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using PyraminxCube.Web.Abstractions;
using PyraminxCube.Web.AspNetCore.Middleware;
using Xunit;

namespace PyraminxCube.Web.AspNetCore.Tests;

/// <summary>
/// 全局异常中间件的异常→状态码映射测试
/// </summary>
public class ExceptionHandlingMiddlewareTests
{
    private static async Task<(HttpContext Context, string Body)> InvokeAsync(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => Task.FromException(exception),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        return (context, await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task 参数异常映射为400与INVALID_ARGUMENT()
    {
        var (context, body) = await InvokeAsync(new ArgumentException("参数无效"));

        Assert.Equal(400, context.Response.StatusCode);
        Assert.Contains("\"success\":false", body);
        Assert.Contains("\"errorCode\":\"INVALID_ARGUMENT\"", body);
        Assert.Contains("\"message\":\"参数无效\"", body);
    }

    [Fact]
    public async Task ForbiddenException映射为403且消息透传()
    {
        var (context, body) = await InvokeAsync(new ForbiddenException("跨租户访问被拒绝"));

        Assert.Equal(403, context.Response.StatusCode);
        Assert.Contains("\"errorCode\":\"FORBIDDEN\"", body);
        Assert.Contains("跨租户访问被拒绝", body);
    }

    [Fact]
    public async Task KeyNotFound映射为404()
    {
        var (context, body) = await InvokeAsync(new KeyNotFoundException());

        Assert.Equal(404, context.Response.StatusCode);
        Assert.Contains("\"errorCode\":\"NOT_FOUND\"", body);
    }

    [Fact]
    public async Task 未知异常映射为500且不泄露细节()
    {
        var (context, body) = await InvokeAsync(new Exception("数据库连接串泄露风险"));

        Assert.Equal(500, context.Response.StatusCode);
        Assert.Contains("\"errorCode\":\"INTERNAL_ERROR\"", body);
        Assert.DoesNotContain("数据库连接串", body);
    }

    [Fact]
    public async Task 响应为camelCase的统一响应格式()
    {
        var (_, body) = await InvokeAsync(new ForbiddenException("x"));

        var json = JsonDocument.Parse(body).RootElement;
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("FORBIDDEN", json.GetProperty("errorCode").GetString());
        Assert.Equal("x", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task 正常请求不受中间件影响()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var called = false;

        var middleware = new ExceptionHandlingMiddleware(
            _ => { called = true; return Task.CompletedTask; },
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.True(called);
        Assert.Equal(200, context.Response.StatusCode);
    }
}
