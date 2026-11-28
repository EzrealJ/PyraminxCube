# API 权限管理功能实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 实现 API 权限管理前后端完整功能，包括 API 分组管理、API 管理、自动扫描

**Architecture:** 后端采用现有 RBAC 框架结构（Core 定义接口+DTO，EfCore 实现服务），前端使用 Ant Design Vue，与 data-dimension 页面风格保持一致

**Tech Stack:** .NET 10, Entity Framework Core, Ant Design Vue, TypeScript

---

## 文件结构概览

```
后端 (已存在部分):
├── PyraminxCube.Rbac.Core/
│   ├── Services/IApiPermissionService.cs      # 已存在 ✅
│   └── Models/Dto/ApiPermissionDtos.cs        # 已存在 ✅
├── PyraminxCube.Rbac.EntityFrameworkCore/
│   ├── Services/ApiPermissionService.cs       # 已存在部分实现
│   └── Entities/ApiPermissionEntities.cs      # 已存在 ✅
└── 需新增:
    └── Controllers/ApiPermissionController.cs # 新增

前端 (需新建):
├── src/api/
│   └── apiPermission.ts                       # 新增
└── src/views/system/
    └── api-permission/
        └── index.vue                          # 新增
```

---

## Task 1: 后端 - 创建 API 权限控制器

**Files:**
- Create: `src/backend/Applications/PyraminxCube.Applications.WebApp/Controllers/Rbac/ApiPermissionController.cs`

**依赖:**
- IApiPermissionService
- 现有控制器参考: UserController 或 RoleController

- [ ] **Step 1: 创建 ApiPermissionController.cs**

```csharp
using Microsoft.AspNetCore.Mvc;
using PyraminxCube.Rbac.Core.Models.Dto;
using PyraminxCube.Rbac.Core.Services;

namespace PyraminxCube.Applications.WebApp.Controllers.Rbac;

[ApiController]
[Route("api/rbac")]
public class ApiPermissionController : ControllerBase
{
    private readonly IApiPermissionService _apiPermissionService;
    private readonly ILogger<ApiPermissionController> _logger;

    public ApiPermissionController(
        IApiPermissionService apiPermissionService,
        ILogger<ApiPermissionController> logger)
    {
        _apiPermissionService = apiPermissionService;
        _logger = logger;
    }

    #region API分组管理

    /// <summary>
    /// 获取API分组列表
    /// </summary>
    [HttpGet("api-groups")]
    public async Task<ApiResponse<List<ApiGroupListItem>>> GetGroups(
        CancellationToken cancellationToken)
    {
        var groups = await _apiPermissionService.GetGroupsAsync(cancellationToken);
        return ApiResponse<List<ApiGroupListItem>>.Ok(groups);
    }

    /// <summary>
    /// 获取API分组及其API列表
    /// </summary>
    [HttpGet("api-groups/with-apis")]
    public async Task<ApiResponse<List<ApiGroupWithApis>>> GetGroupsWithApis(
        CancellationToken cancellationToken)
    {
        var groups = await _apiPermissionService.GetGroupsWithApisAsync(cancellationToken);
        return ApiResponse<List<ApiGroupWithApis>>.Ok(groups);
    }

    /// <summary>
    /// 获取分组下的API列表
    /// </summary>
    [HttpGet("api-groups/{groupId}/apis")]
    public async Task<ApiResponse<List<ApiPermissionSimpleInfo>>> GetGroupApis(
        long groupId,
        CancellationToken cancellationToken)
    {
        // 可复用 GetGroupsWithApis 然后筛选
        var groups = await _apiPermissionService.GetGroupsWithApisAsync(cancellationToken);
        var group = groups.FirstOrDefault(g => g.Id == groupId);
        return ApiResponse<List<ApiPermissionSimpleInfo>>.Ok(group?.Apis ?? []);
    }

    /// <summary>
    /// 创建API分组
    /// </summary>
    [HttpPost("api-groups")]
    public async Task<ApiResponse<long>> CreateGroup(
        [FromBody] CreateApiGroupRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _apiPermissionService.CreateGroupAsync(request, cancellationToken);
        return ApiResponse<long>.Ok(id);
    }

    /// <summary>
    /// 更新API分组
    /// </summary>
    [HttpPut("api-groups/{id}")]
    public async Task<ApiResponse> UpdateGroup(
        long id,
        [FromBody] UpdateApiGroupRequest request,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        await _apiPermissionService.UpdateGroupAsync(request, cancellationToken);
        return ApiResponse.Ok();
    }

    /// <summary>
    /// 删除API分组
    /// </summary>
    [HttpDelete("api-groups/{id}")]
    public async Task<ApiResponse> DeleteGroup(
        long id,
        CancellationToken cancellationToken)
    {
        var (canDelete, apiCount) = await _apiPermissionService.CheckGroupCanDeleteAsync(id, cancellationToken);
        if (!canDelete)
        {
            return ApiResponse.Fail($"该分组下还有 {apiCount} 个API，请先解除关联");
        }
        await _apiPermissionService.DeleteGroupAsync(id, cancellationToken);
        return ApiResponse.Ok();
    }

    #endregion

    #region API权限管理

    /// <summary>
    /// 获取API列表（分页）
    /// </summary>
    [HttpGet("api-permissions")]
    public async Task<ApiResponse<PaginatedResult<ApiPermissionListItem>>> GetApis(
        [FromQuery] ApiPermissionQueryParams queryParams,
        CancellationToken cancellationToken)
    {
        var list = await _apiPermissionService.GetListAsync(queryParams, cancellationToken);
        var total = await _apiPermissionService.GetCountAsync(queryParams, cancellationToken);
        return ApiResponse<PaginatedResult<ApiPermissionListItem>>.Ok(new PaginatedResult<ApiPermissionListItem>
        {
            Items = list,
            Total = total,
            PageIndex = queryParams.PageIndex,
            PageSize = queryParams.PageSize
        });
    }

    /// <summary>
    /// 获取所有API（下拉选择用）
    /// </summary>
    [HttpGet("api-permissions/all")]
    public async Task<ApiResponse<List<ApiPermissionSimpleInfo>>> GetAllApis(
        CancellationToken cancellationToken)
    {
        var apis = await _apiPermissionService.GetAllAsync(cancellationToken);
        return ApiResponse<List<ApiPermissionSimpleInfo>>.Ok(apis);
    }

    /// <summary>
    /// 创建API
    /// </summary>
    [HttpPost("api-permissions")]
    public async Task<ApiResponse<long>> CreateApi(
        [FromBody] CreateApiPermissionRequest request,
        CancellationToken cancellationToken)
    {
        var id = await _apiPermissionService.CreateAsync(request, cancellationToken);
        return ApiResponse<long>.Ok(id);
    }

    /// <summary>
    /// 更新API
    /// </summary>
    [HttpPut("api-permissions/{id}")]
    public async Task<ApiResponse> UpdateApi(
        long id,
        [FromBody] UpdateApiPermissionRequest request,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        await _apiPermissionService.UpdateAsync(request, cancellationToken);
        return ApiResponse.Ok();
    }

    /// <summary>
    /// 删除API
    /// </summary>
    [HttpDelete("api-permissions/{id}")]
    public async Task<ApiResponse> DeleteApi(
        long id,
        CancellationToken cancellationToken)
    {
        await _apiPermissionService.DeleteAsync(id, cancellationToken);
        return ApiResponse.Ok();
    }

    /// <summary>
    /// 绑定API到分组
    /// </summary>
    [HttpPost("api-permissions/bind-group")]
    public async Task<ApiResponse> BindToGroup(
        [FromBody] AssignApiToGroupRequest request,
        CancellationToken cancellationToken)
    {
        await _apiPermissionService.AssignToGroupAsync(request, cancellationToken);
        return ApiResponse.Ok();
    }

    /// <summary>
    /// 批量绑定API到分组
    /// </summary>
    [HttpPost("api-permissions/bind-group/batch")]
    public async Task<ApiResponse> BindBatchToGroup(
        [FromBody] AssignBatchApiToGroupRequest request,
        CancellationToken cancellationToken)
    {
        await _apiPermissionService.AssignBatchToGroupAsync(request, cancellationToken);
        return ApiResponse.Ok();
    }

    #endregion

    #region 自动扫描

    /// <summary>
    /// 扫描API
    /// </summary>
    [HttpPost("api-permissions/scan")]
    public async Task<ApiResponse<ApiScanResult>> ScanApis(
        CancellationToken cancellationToken)
    {
        var result = await _apiPermissionService.ScanFromCodeAsync(cancellationToken);
        return ApiResponse<ApiScanResult>.Ok(result);
    }

    /// <summary>
    /// 导入扫描的API
    /// </summary>
    [HttpPost("api-permissions/import")]
    public async Task<ApiResponse<ApiImportResult>> ImportApis(
        [FromBody] ImportScannedApisRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _apiPermissionService.ImportScannedApisAsync(request, cancellationToken);
        return ApiResponse<ApiImportResult>.Ok(result);
    }

    #endregion
}
```

- [ ] **Step 2: 检查 ApiResponse 和 PaginatedResult 类型是否存在**

如果不存在，需要创建或找到现有的响应类型

- [ ] **Step 3: 注册服务到 DI 容器**

检查 Program.cs 是否已注册 IApiPermissionService

- [ ] **Step 4: 编译验证**

```bash
cd src/backend && dotnet build
```

- [ ] **Step 5: 提交**

```bash
git add src/backend/Applications/PyraminxCube.Applications.WebApp/Controllers/Rbac/ApiPermissionController.cs
git commit -m "feat: add API permission controller"
```

---

## Task 2: 前端 - 创建 API 接口文件

**Files:**
- Create: `src/frontend/rbac-admin/src/api/apiPermission.ts`

**依赖:**
- 参考 dataDimension.ts 的结构

- [ ] **Step 1: 创建 apiPermission.ts**

```typescript
import request from './request'
import type { ApiResponse } from '@/types/api'

// ============ API分组类型 ============

export interface ApiGroupQueryParams {
  keyword?: string
  pageIndex: number
  pageSize: number
}

export interface ApiGroupListItem {
  id: number
  groupCode: string
  groupName: string
  description?: string
  sortOrder: number
  apiCount: number
  createdTime: string
}

export interface ApiGroupWithApis {
  id: number
  groupCode: string
  groupName: string
  description?: string
  sortOrder: number
  apis: ApiPermissionSimpleInfo[]
}

export interface CreateApiGroupRequest {
  groupCode: string
  groupName: string
  description?: string
  sortOrder?: number
}

export interface UpdateApiGroupRequest {
  groupName: string
  description?: string
  sortOrder?: number
}

// ============ API权限类型 ============

export interface ApiPermissionQueryParams {
  keyword?: string
  httpMethod?: string
  groupId?: number
  pageIndex: number
  pageSize: number
}

export interface ApiPermissionListItem {
  id: number
  apiCode: string
  apiName: string
  endpoint: string
  httpMethod: string
  groupId?: number
  groupName?: string
  description?: string
  status: number
  createdTime: string
}

export interface ApiPermissionSimpleInfo {
  id: number
  apiCode: string
  apiName: string
  endpoint: string
  httpMethod: string
}

export interface CreateApiPermissionRequest {
  apiCode: string
  apiName: string
  endpoint: string
  httpMethod: string
  groupId?: number
  description?: string
  status?: number
}

export interface UpdateApiPermissionRequest {
  apiName: string
  endpoint: string
  httpMethod: string
  groupId?: number
  description?: string
  status?: number
}

export interface AssignApiToGroupRequest {
  apiId: number
  groupId?: number
}

export interface AssignBatchApiToGroupRequest {
  apiIds: number[]
  groupId?: number
}

// ============ 扫描类型 ============

export interface ScannedApiInfo {
  apiCode: string
  apiName: string
  endpoint: string
  httpMethod: string
  description?: string
  groupName?: string
  isExisting: boolean
  isNew: boolean
  existingId?: number
}

export interface ApiScanResult {
  totalCount: number
  newCount: number
  existingCount: number
  apis: ScannedApiInfo[]
}

export interface ImportScannedApisRequest {
  apis: ScannedApiInfo[]
  strategy: 'SkipExisting' | 'UpdateExisting'
  autoCreateGroup: boolean
}

export interface ApiImportResult {
  addedCount: number
  updatedCount: number
  skippedCount: number
  createdGroupCount: number
}

// ============ API 方法 ============

export const apiPermissionApi = {
  // ===== API分组管理 =====

  // 获取分组列表
  getGroups(): Promise<ApiResponse<ApiGroupListItem[]>> {
    return request.get('/api/rbac/api-groups')
  },

  // 获取分组及API列表
  getGroupsWithApis(): Promise<ApiResponse<ApiGroupWithApis[]>> {
    return request.get('/api/rbac/api-groups/with-apis')
  },

  // 获取分组下的API
  getGroupApis(groupId: number): Promise<ApiResponse<ApiPermissionSimpleInfo[]>> {
    return request.get(`/api/rbac/api-groups/${groupId}/apis`)
  },

  // 创建分组
  createGroup(data: CreateApiGroupRequest): Promise<ApiResponse<number>> {
    return request.post('/api/rbac/api-groups', data)
  },

  // 更新分组
  updateGroup(id: number, data: UpdateApiGroupRequest): Promise<ApiResponse> {
    return request.put(`/api/rbac/api-groups/${id}`, data)
  },

  // 删除分组
  deleteGroup(id: number): Promise<ApiResponse> {
    return request.delete(`/api/rbac/api-groups/${id}`)
  },

  // ===== API权限管理 =====

  // 获取API列表（分页）
  getApis(params: ApiPermissionQueryParams): Promise<ApiResponse<any>> {
    return request.get('/api/rbac/api-permissions', { params })
  },

  // 获取所有API（下拉选择）
  getAllApis(): Promise<ApiResponse<ApiPermissionSimpleInfo[]>> {
    return request.get('/api/rbac/api-permissions/all')
  },

  // 创建API
  createApi(data: CreateApiPermissionRequest): Promise<ApiResponse<number>> {
    return request.post('/api/rbac/api-permissions', data)
  },

  // 更新API
  updateApi(id: number, data: UpdateApiPermissionRequest): Promise<ApiResponse> {
    return request.put(`/api/rbac/api-permissions/${id}`, data)
  },

  // 删除API
  deleteApi(id: number): Promise<ApiResponse> {
    return request.delete(`/api/rbac/api-permissions/${id}`)
  },

  // 绑定API到分组
  bindToGroup(data: AssignApiToGroupRequest): Promise<ApiResponse> {
    return request.post('/api/rbac/api-permissions/bind-group', data)
  },

  // 批量绑定API到分组
  bindBatchToGroup(data: AssignBatchApiToGroupRequest): Promise<ApiResponse> {
    return request.post('/api/rbac/api-permissions/bind-group/batch', data)
  },

  // ===== 自动扫描 =====

  // 扫描API
  scanApis(): Promise<ApiResponse<ApiScanResult>> {
    return request.post('/api/rbac/api-permissions/scan')
  },

  // 导入API
  importApis(data: ImportScannedApisRequest): Promise<ApiResponse<ApiImportResult>> {
    return request.post('/api/rbac/api-permissions/import', data)
  }
}
```

- [ ] **Step 2: 提交**

```bash
git add src/frontend/rbac-admin/src/api/apiPermission.ts
git commit -m "feat: add API permission frontend API definitions"
```

---

## Task 3: 前端 - 创建 API 权限管理页面

**Files:**
- Create: `src/frontend/rbac-admin/src/views/system/api-permission/index.vue`

**依赖:**
- apiPermission.ts
- 参考 data-dimension/index.vue 的样式

- [ ] **Step 1: 创建 api-permission 目录**

```bash
mkdir -p src/frontend/rbac-admin/src/views/system/api-permission
```

- [ ] **Step 2: 创建 index.vue 页面组件**

实现三 Tab 切换布局：

```vue
<template>
  <div class="api-permission-management">
    <a-tabs v-model:activeKey="activeTab">
      <!-- API分组 Tab -->
      <a-tab-pane key="group" tab="API分组">
        <!-- 分组管理内容 -->
      </a-tab-pane>

      <!-- API管理 Tab -->
      <a-tab-pane key="permission" tab="API管理">
        <!-- API管理内容 -->
      </a-tab-pane>

      <!-- 自动扫描 Tab -->
      <a-tab-pane key="scan" tab="自动扫描">
        <!-- 扫描内容 -->
      </a-tab-pane>
    </a-tabs>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue'
import { apiPermissionApi, type ApiGroupListItem, type ApiPermissionListItem, type ScannedApiInfo } from '@/api/apiPermission'

// Tab 切换
const activeTab = ref('group')

// ===== API分组管理 =====
const groupLoading = ref(false)
const groupList = ref<ApiGroupListItem[]>([])
const groupPagination = ref({ current: 1, pageSize: 20, total: 0 })

// 弹窗
const groupModalVisible = ref(false)
const editingGroup = ref<ApiGroupListItem | null>(null)
const groupForm = ref({ groupCode: '', groupName: '', description: '', sortOrder: 0 })

// 方法：加载分组列表、CRUD操作

// ===== API管理 =====
const apiLoading = ref(false)
const apiList = ref<ApiPermissionListItem[]>([])
const apiPagination = ref({ current: 1, pageSize: 20, total: 0 })
const apiQueryParams = ref({ keyword: '', httpMethod: '', groupId: undefined, pageIndex: 1, pageSize: 20 })
const allGroups = ref<{id: number, groupName: string}[]>([])

// 弹窗
const apiModalVisible = ref(false)
const editingApi = ref<ApiPermissionListItem | null>(null)
const apiForm = ref({ apiCode: '', apiName: '', endpoint: '', httpMethod: 'GET', groupId: undefined, description: '', status: 1 })

// 分组穿梭框
const groupTransferVisible = ref(false)
const groupTransferTargetKeys = ref<string[]>([])

// 方法：加载API列表、CRUD操作、分配分组

// ===== 自动扫描 =====
const scanLoading = ref(false)
const scanResult = ref<ScannedApiInfo[]>([])
const importLoading = ref(false)

// 方法：扫描、导入
</script>
```

详细内容需实现：
- Tab 1: API分组列表、增删改查、查看分组下API
- Tab 2: API列表（筛选）、增删改查、分配到分组
- Tab 3: 扫描按钮、扫描结果展示、批量导入

- [ ] **Step 3: 注册路由**

在路由配置中添加 api-permission 页面

- [ ] **Step 4: 提交**

```bash
git add src/frontend/rbac-admin/src/views/system/api-permission/
git commit -m "feat: add API permission management frontend page"
```

---

## Task 4: 功能测试与验证

**Files:**
- 测试后端 API
- 测试前端页面

- [ ] **Step 1: 启动后端服务**

```bash
cd src/backend/Applications/PyraminxCube.Applications.WebApp && dotnet run
```

- [ ] **Step 2: 使用 Swagger 或 Postman 测试 API**

- GET /api/rbac/api-groups - 获取分组列表
- POST /api/rbac/api-groups - 创建分组
- GET /api/rbac/api-permissions - 获取API列表
- POST /api/rbac/api-permissions/scan - 扫描API

- [ ] **Step 3: 启动前端服务**

```bash
cd src/frontend/rbac-admin && npm run dev
```

- [ ] **Step 4: 页面功能测试**

- 测试 API分组 Tab：增删改查
- 测试 API管理 Tab：增删改查、分配分组
- 测试 自动扫描 Tab：扫描、导入

- [ ] **Step 5: 提交**

```bash
git add .
git commit -m "test: verify API permission management functionality"
```

---

## 任务依赖关系

```
Task 1 (后端控制器) 
    ↓
Task 2 (前端API)
    ↓
Task 3 (前端页面)
    ↓
Task 4 (测试验证)
```

每个任务完成后即可提交，不需等待后续任务。