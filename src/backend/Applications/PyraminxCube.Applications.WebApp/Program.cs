using Microsoft.OpenApi.Models;
using PyraminxCube.AuditLog.EntityFrameworkCore;
using PyraminxCube.AuditLog.EntityFrameworkCore.Extensions;
using PyraminxCube.Ideas.EntityFrameworkCore;
using PyraminxCube.Ideas.EntityFrameworkCore.Extensions;
using PyraminxCube.Oidc;
using PyraminxCube.Rbac.AspNetCore.Extensions;
using PyraminxCube.Rbac.EntityFrameworkCore;
using PyraminxCube.Rbac.EntityFrameworkCore.Extensions;
using PyraminxCube.Scheduling;
using PyraminxCube.Todos.EntityFrameworkCore;
using PyraminxCube.Todos.EntityFrameworkCore.Extensions;
using PyraminxCube.Web.AspNetCore.Extensions;
using PyraminxCube.Web.AspNetCore.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "PyraminxCube API", Version = "v1" });

    // Swagger Bearer 授权配置
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT 授权头。格式：Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// 配置 RBAC 数据库服务
builder.Services.AddRbacEntityFrameworkCore(options =>
{
    options.DbType = RbacDbType.Sqlite;
    options.ConnectionString = builder.Configuration.GetConnectionString("RbacDb")
        ?? "Data Source=rbac.db";
});

// 配置 RBAC ASP.NET Core 服务（授权处理器、当前用户等）
builder.Services.AddRbacAspNetCore();

// 配置审计日志服务（独立 AuditLog 库）
builder.Services.AddAuditLogEntityFrameworkCore(options =>
{
    options.DbType = AuditLogDbType.Sqlite;
    options.ConnectionString = builder.Configuration.GetConnectionString("AuditLogDb")
        ?? "Data Source=auditlog.db";
});

// 配置点子库服务（独立 Ideas 库）
builder.Services.AddIdeasEntityFrameworkCore(options =>
{
    options.DbType = IdeasDbType.Sqlite;
    options.ConnectionString = builder.Configuration.GetConnectionString("IdeasDb")
        ?? "Data Source=ideas.db";
});

// 配置待办中心服务（独立 Todos 库）
builder.Services.AddTodosEntityFrameworkCore(options =>
{
    options.DbType = TodosDbType.Sqlite;
    options.ConnectionString = builder.Configuration.GetConnectionString("TodosDb")
        ?? "Data Source=todos.db";
});

// 定时调度：待办逾期扫描（Scheduling 积木；多实例部署时经 Redis 分布式锁防重复）
builder.Services.AddScheduledJobs();
builder.Services.AddScheduledJob<PyraminxCube.Applications.WebApp.SchedulingJobs.TodoOverdueScanJob>(options =>
{
    options.IntervalSeconds = 300;
    options.UseDistributedLock = false; // 单实例部署；扩展多实例时开启（需注册 Redis 锁）
});

// OIDC 提供方：PyraminxCube 作为 IdP（授权码+PKCE / client_credentials / userinfo）
// issuer 必须是外部可访问地址（K8s 用环境变量 Oidc__Issuer 覆盖）
var oidcIssuer = builder.Configuration["Oidc:Issuer"] ?? "http://localhost:5022";
builder.Services.AddOidcProvider(
    issuer: oidcIssuer,
    connectionString: builder.Configuration.GetConnectionString("OidcDb") ?? "Data Source=oidc.db",
    isDevelopment: builder.Environment.IsDevelopment(),
    configureClients: provider =>
    {
        provider.EnsureClientCredentialsClientAsync(
            clientId: "demo-service",
            clientSecret: "demo-service-secret",
            displayName: "演示服务（机器对机器）").GetAwaiter().GetResult();
        provider.EnsurePublicSpaClientAsync(
            clientId: "pyraminx-admin",
            displayName: "PyraminxCube 管理端",
            scopes: ["openid", "profile", "email"],
            redirectUris: "http://192.168.28.50:30522/api/auth/oidc/callback").GetAwaiter().GetResult();
    });

// OIDC SPA 联合会话桥的 cookie 方案
PyraminxCube.Applications.WebApp.Controllers.OidcInteractionController.AddSessionScheme(builder.Services);

// 配置 JWT 认证闭环（积木块 Web）：选项绑定、签名密钥启动校验、JwtBearer 配置与令牌签发服务
builder.Services.AddWebJwtAuthentication(builder.Configuration, builder.Environment);

// OIDC 依赖方选项（外部登录；Enabled=false 时端点 404）
builder.Services.Configure<PyraminxCube.Applications.WebApp.Auth.OidcOptions>(
    builder.Configuration.GetSection("Authentication:Oidc"));

var app = builder.Build();

// 全局异常处理（积木块 Web）
app.UseExceptionHandling();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// 认证必须在授权之前
app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

// 数据库初始化：所有环境确保表结构存在（已存在时为 no-op），生产部署不再缺表。
// 种子数据（内置角色/权限目录/默认 admin）默认仅开发环境注入；
// 生产如需引导初始数据，显式配置 Rbac:EnableSeeding=true（种子幂等，可重复执行）。
var enableSeeding = app.Configuration.GetValue("Rbac:EnableSeeding", app.Environment.IsDevelopment());
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<RbacDbContext>();
    await dbContext.Database.EnsureCreatedAsync();

    var auditLogContext = scope.ServiceProvider.GetRequiredService<AuditLogDbContext>();
    await auditLogContext.Database.EnsureCreatedAsync();

    var ideasContext = scope.ServiceProvider.GetRequiredService<IdeasDbContext>();
    await ideasContext.Database.EnsureCreatedAsync();

    var todosContext = scope.ServiceProvider.GetRequiredService<TodosDbContext>();
    await todosContext.Database.EnsureCreatedAsync();

    var oidcContext = scope.ServiceProvider.GetRequiredService<OidcDbContext>();
    await oidcContext.Database.EnsureCreatedAsync();

    if (enableSeeding)
    {
        var seeder = scope.ServiceProvider.GetRequiredService<PyraminxCube.Rbac.EntityFrameworkCore.Seeding.RbacDataSeeder>();
        await seeder.SeedAsync();
    }
}

app.Run();

/// <summary>
/// 供集成测试 WebApplicationFactory 使用
/// </summary>
public partial class Program { }
