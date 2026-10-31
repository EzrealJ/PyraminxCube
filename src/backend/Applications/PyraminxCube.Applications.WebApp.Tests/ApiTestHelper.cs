using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PyraminxCube.Applications.WebApp.Tests;

/// <summary>
/// 统一 API 响应包裹层（对应 Common/ApiResponse.cs 的 {success, data, message} 结构）的测试端反序列化模型
/// </summary>
public sealed class ApiEnvelope
{
    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 响应消息
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// 响应数据（保持原始 JSON 结构，由各测试按需解析）
    /// </summary>
    public JsonElement? Data { get; set; }
}

/// <summary>
/// 集成测试辅助方法：ApiResponse 包裹层解析、登录、创建用户与带 Bearer 令牌的 HTTP 调用
/// </summary>
public static class ApiTestHelper
{
    /// <summary>
    /// 与 WebApp 默认 MVC JSON 序列化保持一致（camelCase、属性名大小写不敏感）
    /// </summary>
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// 种子超级管理员账号
    /// </summary>
    public const string AdminUsername = "admin";

    /// <summary>
    /// 种子超级管理员密码
    /// </summary>
    public const string AdminPassword = "Admin@123456";

    /// <summary>
    /// 解析响应体中的 ApiResponse 包裹层
    /// </summary>
    /// <param name="response">HTTP 响应</param>
    /// <returns>反序列化后的包裹层</returns>
    public static async Task<ApiEnvelope> ParseAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();

        try
        {
            return JsonSerializer.Deserialize<ApiEnvelope>(json, JsonOptions)
                ?? throw new InvalidOperationException("响应体不是合法的 ApiResponse JSON");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"响应体不是合法 JSON：{json}", ex);
        }
    }

    /// <summary>
    /// 登录并返回 accessToken（登录失败时抛出异常并附带诊断信息）
    /// </summary>
    /// <param name="client">HTTP 客户端</param>
    /// <param name="username">用户名</param>
    /// <param name="password">密码</param>
    /// <returns>accessToken</returns>
    public static async Task<string> LoginAsync(this HttpClient client, string username, string password)
    {
        var response = await client.PostJsonAsync("/api/auth/login", new { username, password });
        var envelope = await ParseAsync(response);

        if (!response.IsSuccessStatusCode || envelope.Data is not { ValueKind: JsonValueKind.Object })
        {
            throw new InvalidOperationException(
                $"用户 {username} 登录失败：HTTP {(int)response.StatusCode}，{envelope.Message}");
        }

        var accessToken = envelope.Data.Value.GetProperty("accessToken").GetString();
        if (string.IsNullOrEmpty(accessToken))
        {
            throw new InvalidOperationException($"用户 {username} 的登录响应缺少 accessToken");
        }

        return accessToken;
    }

    /// <summary>
    /// 以管理员身份创建普通用户，返回新用户ID（对应 CreateUserRequest：Username/Email/Password/Nickname）
    /// </summary>
    /// <param name="client">HTTP 客户端</param>
    /// <param name="adminToken">管理员 accessToken</param>
    /// <param name="username">用户名</param>
    /// <param name="password">初始密码</param>
    /// <param name="nickname">昵称（可选）</param>
    /// <returns>新用户ID</returns>
    public static async Task<long> CreateUserAsync(
        this HttpClient client,
        string adminToken,
        string username,
        string password,
        string? nickname = null)
    {
        var response = await client.PostJsonAsync(
            "/api/Users",
            new { username, email = $"{username}@test.local", password, nickname },
            adminToken);
        var envelope = await ParseAsync(response);

        if (!response.IsSuccessStatusCode || envelope.Data is not { ValueKind: JsonValueKind.Object })
        {
            throw new InvalidOperationException(
                $"创建用户 {username} 失败：HTTP {(int)response.StatusCode}，{envelope.Message}");
        }

        return envelope.Data.Value.GetProperty("id").GetInt64();
    }

    /// <summary>
    /// 发送带可选 Bearer 令牌的 GET 请求
    /// </summary>
    public static async Task<HttpResponseMessage> GetAsync(
        this HttpClient client, string requestUri, string? accessToken = null, string? tenantIdHeader = null)
        => await SendAsync(client, HttpMethod.Get, requestUri, null, accessToken, tenantIdHeader);

    /// <summary>
    /// 发送带可选 Bearer 令牌的 POST JSON 请求
    /// </summary>
    public static async Task<HttpResponseMessage> PostJsonAsync(
        this HttpClient client, string requestUri, object? body, string? accessToken = null, string? tenantIdHeader = null)
        => await SendAsync(client, HttpMethod.Post, requestUri, body, accessToken, tenantIdHeader);

    /// <summary>
    /// 发送带可选 Bearer 令牌的 PUT JSON 请求
    /// </summary>
    public static async Task<HttpResponseMessage> PutJsonAsync(
        this HttpClient client, string requestUri, object? body, string? accessToken = null, string? tenantIdHeader = null)
        => await SendAsync(client, HttpMethod.Put, requestUri, body, accessToken, tenantIdHeader);

    /// <summary>
    /// 发送带可选 Bearer 令牌的 PATCH JSON 请求
    /// </summary>
    public static async Task<HttpResponseMessage> PatchJsonAsync(
        this HttpClient client, string requestUri, object? body, string? accessToken = null, string? tenantIdHeader = null)
        => await SendAsync(client, HttpMethod.Patch, requestUri, body, accessToken, tenantIdHeader);

    /// <summary>
    /// 统一发送请求：按需附加 Authorization: Bearer 头、X-Tenant-Id 头与 JSON 请求体
    /// </summary>
    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string requestUri,
        object? body,
        string? accessToken,
        string? tenantIdHeader = null)
    {
        using var request = new HttpRequestMessage(method, requestUri);

        if (!string.IsNullOrEmpty(accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        if (!string.IsNullOrEmpty(tenantIdHeader))
        {
            request.Headers.Add("X-Tenant-Id", tenantIdHeader);
        }

        if (body is not null)
        {
            request.Content = new StringContent(
                JsonSerializer.Serialize(body, JsonOptions),
                Encoding.UTF8,
                "application/json");
        }

        return await client.SendAsync(request);
    }

    /// <summary>
    /// 从 me/permissions 响应的 data 中解析 apiPermissions 数组。
    /// 兼容两种形态：data.apiPermissions（平铺）与 data.permissions.apiPermissions（嵌套 UserPermissions）
    /// </summary>
    /// <param name="data">me/permissions 响应的 data 节点</param>
    /// <returns>apiPermissions 数组节点；未找到时返回 default</returns>
    public static JsonElement ResolveApiPermissions(JsonElement data)
    {
        if (data.ValueKind == JsonValueKind.Object)
        {
            if (data.TryGetProperty("apiPermissions", out var direct) && direct.ValueKind == JsonValueKind.Array)
            {
                return direct;
            }

            if (data.TryGetProperty("permissions", out var nested)
                && nested.ValueKind == JsonValueKind.Object
                && nested.TryGetProperty("apiPermissions", out var inner)
                && inner.ValueKind == JsonValueKind.Array)
            {
                return inner;
            }
        }

        return default;
    }
}
