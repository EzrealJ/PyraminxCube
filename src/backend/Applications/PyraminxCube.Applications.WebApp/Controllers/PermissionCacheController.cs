using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PyraminxCube.Rbac.AspNetCore.Authorization;
using PyraminxCube.Rbac.Core.Abstractions;

namespace PyraminxCube.Applications.WebApp.Controllers;

/// <summary>
/// 权限缓存控制器
/// </summary>
[Authorize]
public class PermissionCacheController : BaseController
{
    private readonly IPermissionService _permissionService;

    public PermissionCacheController(IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    /// <summary>
    /// 手动刷新当前租户的权限缓存（文档 S-004）
    /// </summary>
    [HttpPost("refresh")]
    [ApiPermission("rbac:permission-cache:refresh")]
    public async Task<ActionResult> Refresh()
    {
        await _permissionService.RefreshTenantPermissionCacheAsync(CurrentTenantId);

        return Success("权限缓存已刷新");
    }
}
