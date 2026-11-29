using Microsoft.EntityFrameworkCore;
using PyraminxCube.Rbac.Core.Models;
using PyraminxCube.Rbac.Core.Security;
using PyraminxCube.Rbac.Core.Services;
using PyraminxCube.Rbac.EntityFrameworkCore.Entities;

namespace PyraminxCube.Rbac.EntityFrameworkCore.Services;

/// <summary>
/// 外部身份联合服务实现：绑定查询、邮箱匹配绑定、自动建档
/// </summary>
public class ExternalIdentityService(RbacDbContext dbContext) : IExternalIdentityService
{
    private const long DefaultTenantId = 1;

    /// <inheritdoc />
    public async Task<ExternalIdentityBinding?> FindByProviderSubjectAsync(
        string provider, string subject, CancellationToken cancellationToken = default)
        => await dbContext.UserExternalIdentities.AsNoTracking()
            .Where(x => x.Provider == provider && x.Subject == subject)
            .Select(x => new ExternalIdentityBinding
            {
                Id = x.Id,
                UserId = x.UserId,
                Provider = x.Provider,
                Subject = x.Subject
            })
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task BindAsync(long userId, string provider, string subject, string? email, long tenantId,
        CancellationToken cancellationToken = default)
    {
        // 幂等：已绑定则直接返回
        var exists = await dbContext.UserExternalIdentities
            .AnyAsync(x => x.Provider == provider && x.Subject == subject, cancellationToken);
        if (exists)
        {
            return;
        }

        dbContext.UserExternalIdentities.Add(new RbacUserExternalIdentity
        {
            TenantId = tenantId,
            UserId = userId,
            Provider = provider,
            Subject = subject,
            Email = email,
            BindTime = DateTimeOffset.UtcNow,
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ExternalIdentityProvisionResult> AutoProvisionAsync(
        string provider, string subject, string? email, string? displayName, long tenantId,
        CancellationToken cancellationToken = default)
    {
        // 1. 已有绑定：直接返回
        var binding = await FindByProviderSubjectAsync(provider, subject, cancellationToken);
        if (binding != null)
        {
            var existingUser = await dbContext.Users.AsNoTracking()
                .Where(u => u.Id == binding.UserId)
                .Select(u => new { u.Username })
                .FirstOrDefaultAsync(cancellationToken);

            return new ExternalIdentityProvisionResult
            {
                UserId = binding.UserId,
                Username = existingUser?.Username ?? string.Empty,
                IsNewUser = false
            };
        }

        // 2. 邮箱匹配已有用户：绑定
        if (!string.IsNullOrWhiteSpace(email))
        {
            var matchedUser = await dbContext.Users
                .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted, cancellationToken);
            if (matchedUser != null)
            {
                await BindAsync(matchedUser.Id, provider, subject, email, matchedUser.TenantId, cancellationToken);
                return new ExternalIdentityProvisionResult
                {
                    UserId = matchedUser.Id,
                    Username = matchedUser.Username,
                    IsNewUser = false
                };
            }
        }

        // 3. 自动建档：随机密码（仅外部登录，密码通道不可用）
        var baseName = !string.IsNullOrWhiteSpace(email) && email.Contains('@')
            ? email.Split('@')[0]
            : $"{provider}user";
        var username = await EnsureUniqueUsernameAsync(baseName, cancellationToken);

        var user = new RbacUser
        {
            TenantId = tenantId,
            Username = username,
            Email = email ?? $"{subject}@{provider}.local",
            Password = PasswordHasher.Hash(Convert.ToBase64String(Guid.NewGuid().ToByteArray())),
            Status = 1,
            IsSuperAdmin = false,
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        };
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        var profile = new RbacUserProfile
        {
            TenantId = tenantId,
            UserId = user.Id,
            Nickname = string.IsNullOrWhiteSpace(displayName) ? username : displayName,
            CreateTime = DateTimeOffset.UtcNow,
            ModifyTime = DateTimeOffset.UtcNow
        };
        dbContext.UserProfiles.Add(profile);
        await dbContext.SaveChangesAsync(cancellationToken);

        await BindAsync(user.Id, provider, subject, email, tenantId, cancellationToken);

        return new ExternalIdentityProvisionResult
        {
            UserId = user.Id,
            Username = user.Username,
            IsNewUser = true
        };
    }

    /// <summary>
    /// 用户名去重：冲突时追加序号
    /// </summary>
    private async Task<string> EnsureUniqueUsernameAsync(string baseName, CancellationToken cancellationToken)
    {
        var candidate = baseName;
        var suffix = 1;
        while (await dbContext.Users.AnyAsync(u => u.Username == candidate, cancellationToken))
        {
            candidate = $"{baseName}{suffix++}";
        }

        return candidate;
    }
}
