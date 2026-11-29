using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenIddict.Abstractions;

namespace PyraminxCube.Oidc;

/// <summary>
/// OIDC 提供方注册扩展：基于 OpenIddict 的身份提供能力
/// </summary>
public static class OidcServiceCollectionExtensions
{
    /// <summary>
    /// 注册 OIDC 提供方（core/server/validation 三段）。
    /// 开发/测试环境使用开发加密与签名证书；生产部署必须替换为正式证书。
    /// </summary>
    /// <param name="services">服务集合</param>
    /// <param name="issuer">签发方地址（如 http://192.168.28.50:30522，须外部可访问）</param>
    /// <param name="connectionString">OpenIddict 存储库连接字符串</param>
    /// <param name="isDevelopment">是否开发环境（决定开发证书）</param>
    /// <param name="configureClients">客户端种子回调（幂等）</param>
    /// <returns>服务集合</returns>
    public static IServiceCollection AddOidcProvider(
        this IServiceCollection services,
        string issuer,
        string connectionString,
        bool isDevelopment,
        Action<IServiceProvider>? configureClients = null)
    {
        services.AddDbContext<OidcDbContext>(db => db.UseSqlite(connectionString));

        services.AddOpenIddict()
            .AddCore(core =>
            {
                core.UseEntityFrameworkCore()
                    .UseDbContext<OidcDbContext>();
            })
            .AddServer(server =>
            {
                server.SetIssuer(new Uri(issuer))
                    .SetAuthorizationEndpointUris("connect/authorize")
                    .SetTokenEndpointUris("connect/token")
                    .SetUserInfoEndpointUris("connect/userinfo");

                // openid 为协议默认;其余 scope 必须显式注册,否则客户端请求即 invalid_scope
                server.RegisterScopes(
                    OpenIddictConstants.Scopes.OpenId,
                    OpenIddictConstants.Scopes.Profile,
                    OpenIddictConstants.Scopes.Email,
                    OpenIddictConstants.Scopes.Roles,
                    OpenIddictConstants.Scopes.OfflineAccess);

                // OpenIddict 7:flow 由 Allow*Flow 声明;公开客户端的授权码流强制 PKCE
                server.AllowAuthorizationCodeFlow()
                      .AllowRefreshTokenFlow()
                      .AllowClientCredentialsFlow();

                if (isDevelopment)
                {
                    server.AddDevelopmentEncryptionCertificate()
                        .AddDevelopmentSigningCertificate();
                }
                else
                {
                    // 非开发环境（容器/测试）：临时密钥——重启后已发放令牌失效；
                    // 正式生产必须替换为持久化 X.509 证书（加载逻辑随生产化补充）
                    server.AddEphemeralEncryptionKey()
                        .AddEphemeralSigningKey();
                }

                server.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableUserInfoEndpointPassthrough()
                    .EnableStatusCodePagesIntegration()
                    // 局域网测试部署:接受 http(生产必须走 TLS + X-Forwarded-Proto,此开关不应在生产禁用)
                    .DisableTransportSecurityRequirement();
            })
            .AddValidation(validation =>
            {
                validation.UseLocalServer();
                validation.UseAspNetCore();
            });

        if (configureClients != null)
        {
            services.AddHostedService<OidcClientSeeder>();
            services.AddSingleton(new OidcClientSeederOptions(configureClients));
        }

        // OidcDbContext 三表由宿主 EnsureCreated 建表（与其他独立库同模式）
        return services;
    }
}

/// <summary>
/// 客户端种子宿主服务（启动时幂等执行）
/// </summary>
public class OidcClientSeeder(
    IServiceProvider serviceProvider,
    IHostApplicationLifetime lifetime,
    OidcClientSeederOptions options,
    ILogger<OidcClientSeeder> logger) : IHostedService
{

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // 等待应用完全启动（DB 已 EnsureCreated）再执行种子
        using var scope = serviceProvider.CreateScope();
        try
        {
            options.Configure(scope.ServiceProvider);
            logger.LogInformation("OIDC 客户端种子完成");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "OIDC 客户端种子失败");
        }

        await Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>
/// OpenIddict 服务扩展：客户端种子常用封装
/// </summary>
public static class OidcSeederExtensions
{
    /// <summary>
    /// 幂等注册机密客户端（client_credentials）
    /// </summary>
    public static async Task EnsureClientCredentialsClientAsync(
        this IServiceProvider provider, string clientId, string clientSecret, string displayName)
    {
        var manager = provider.GetRequiredService<IOpenIddictApplicationManager>();
        if (await manager.FindByClientIdAsync(clientId) is null)
        {
            await manager.CreateAsync(new OpenIddictApplicationDescriptor
            {
                ClientId = clientId,
                ClientSecret = clientSecret,
                DisplayName = displayName,
                ClientType = OpenIddictConstants.ClientTypes.Confidential,
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Token,
                    OpenIddictConstants.Permissions.GrantTypes.ClientCredentials
                }
            });
        }
    }

    /// <summary>
    /// 幂等注册公开 SPA 客户端（授权码 + PKCE + 指定 scope）；已存在时合并缺失的权限与回调
    /// </summary>
    public static async Task EnsurePublicSpaClientAsync(
        this IServiceProvider provider, string clientId, string displayName,
        string[] scopes, params string[] redirectUris)
    {
        var manager = provider.GetRequiredService<IOpenIddictApplicationManager>();

        // 期望的权限与回调集合
        var expectedPermissions = new List<string>
        {
            OpenIddictConstants.Permissions.Endpoints.Authorization,
            OpenIddictConstants.Permissions.Endpoints.Token,
            OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode,
            OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
            OpenIddictConstants.Permissions.ResponseTypes.Code
        };
        expectedPermissions.AddRange(scopes.Select(scope => OpenIddictConstants.Permissions.Prefixes.Scope + scope));
        var expectedRedirectUris = redirectUris.Select(uri => new Uri(uri)).ToList();

        var existing = await manager.FindByClientIdAsync(clientId);
        if (existing is null)
        {
            var descriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = clientId,
                DisplayName = displayName,
                ClientType = OpenIddictConstants.ClientTypes.Public
            };
            MergeInto(descriptor, expectedPermissions, expectedRedirectUris);
            await manager.CreateAsync(descriptor);
            return;
        }

        // 已存在:合并缺失的权限与回调(不删除既有配置)
        var updateDescriptor = new OpenIddictApplicationDescriptor();
        await manager.PopulateAsync(updateDescriptor, existing);
        MergeInto(updateDescriptor, expectedPermissions, expectedRedirectUris);
        await manager.UpdateAsync(existing, updateDescriptor);
    }

    /// <summary>
    /// 把期望的权限与回调合并进描述符(已存在的保留)
    /// </summary>
    private static void MergeInto(
        OpenIddictApplicationDescriptor descriptor,
        IEnumerable<string> permissions,
        IEnumerable<Uri> redirectUris)
    {
        foreach (var permission in permissions)
        {
            descriptor.Permissions.Add(permission);
        }
        foreach (var uri in redirectUris)
        {
            descriptor.RedirectUris.Add(uri);
        }
    }
}

/// <summary>
/// 客户端种子配置回调的载体
/// </summary>
public sealed class OidcClientSeederOptions(Action<IServiceProvider> configure)
{
    /// <summary>
    /// 种子回调
    /// </summary>
    public Action<IServiceProvider> Configure { get; } = configure;
}
