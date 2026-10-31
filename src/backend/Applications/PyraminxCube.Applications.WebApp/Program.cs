using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PyraminxCube.Applications.WebApp.Auth;
using PyraminxCube.Applications.WebApp.Middleware;
using PyraminxCube.Rbac.AspNetCore.Extensions;
using PyraminxCube.Rbac.EntityFrameworkCore;
using PyraminxCube.Rbac.EntityFrameworkCore.Extensions;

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

// 配置 JWT 选项
var jwtSection = builder.Configuration.GetSection("Authentication:Jwt");
builder.Services.Configure<JwtOptions>(jwtSection);
var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();

// 启动即校验签名密钥：缺失/过短/沿用开发默认密钥时拒绝启动，防止生产环境用弱密钥签发可伪造令牌
ValidateJwtOptions(jwtOptions, builder.Environment);

// 配置 JwtBearer 认证
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // refresh 令牌不得当 access 令牌使用
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var tokenType = context.Principal?.FindFirst("token_type")?.Value;
                if (tokenType != JwtTokenService.TokenTypeAccess)
                {
                    context.Fail("invalid token type");
                }
                return Task.CompletedTask;
            }
        };
    });

// 注册 JWT 令牌签发服务
builder.Services.AddSingleton<JwtTokenService>();

var app = builder.Build();

// 全局异常处理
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

    if (enableSeeding)
    {
        var seeder = scope.ServiceProvider.GetRequiredService<PyraminxCube.Rbac.EntityFrameworkCore.Seeding.RbacDataSeeder>();
        await seeder.SeedAsync();
    }
}

app.Run();

/// <summary>
/// 校验 JWT 签名密钥配置：任何环境下缺失或长度不足 32 字符（HS256 安全要求）都拒绝启动；
/// 非开发环境额外拒绝沿用开发默认密钥（该值已随仓库公开，任何人都可伪造令牌）。
/// </summary>
static void ValidateJwtOptions(JwtOptions options, IWebHostEnvironment environment)
{
    // 与 appsettings.Development.json 中的开发默认密钥保持一致（仅用于拒绝生产沿用，不是可用密钥）
    const string developmentDefaultSecret = "PyraminxCube-Dev-Secret-Key-Must-Be-At-Least-32-Chars!";

    if (string.IsNullOrWhiteSpace(options.Secret) || options.Secret.Trim().Length < 32)
    {
        throw new InvalidOperationException(
            "Authentication:Jwt:Secret 未配置或长度不足 32 字符，拒绝启动。" +
            "请通过环境变量 Authentication__Jwt__Secret、user-secrets 或生产配置提供独立签名密钥。");
    }

    if (!environment.IsDevelopment() && options.Secret == developmentDefaultSecret)
    {
        throw new InvalidOperationException(
            "非开发环境禁止使用开发默认 JWT 签名密钥（该值已随仓库公开），拒绝启动。" +
            "请为生产环境配置独立的 Authentication:Jwt:Secret。");
    }
}

/// <summary>
/// 供集成测试 WebApplicationFactory 使用
/// </summary>
public partial class Program { }
