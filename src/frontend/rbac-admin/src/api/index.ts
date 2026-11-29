import http from './http'

// ─── 类型 ───

export interface LoginResponse {
  accessToken: string
  refreshToken: string
  expiresInSeconds: number
  userId: number
  username: string
  nickname?: string
  isSuperAdmin: boolean
  roleIds: number[]
}

export interface FeatureNode {
  id: number
  featureCode: string
  featureName: string
  featureType: number // 1 模块 2 页面 3 按钮
  parentId?: number | null
  path?: string | null
  icon?: string | null
  component?: string | null
  isHidden: boolean
  sortOrder: number
  status: number
  apiCodes: string[]
  children: FeatureNode[]
}

export interface FeaturePayload {
  featureCode?: string
  featureName: string
  featureType: number
  parentId?: number | null
  path?: string | null
  icon?: string | null
  component?: string | null
  isHidden?: boolean
  sortOrder?: number
  status?: number
  description?: string | null
}

export interface UserListItem {
  id: number
  username: string
  email: string
  status: number
  isSuperAdmin: boolean
  nickname?: string
  roles: { id: number; roleCode: string; roleName: string }[]
  createdTime: string
}

export interface UserPage {
  items: UserListItem[]
  totalCount: number
  pageIndex: number
  pageSize: number
  totalPages: number
}

export interface RoleListItem {
  id: number
  roleCode: string
  roleName: string
  description?: string
  userCount?: number
  createdTime: string
}

export interface AuditLogItem {
  id: number
  userId: number
  username: string
  module: string
  action: string
  targetType: string
  targetId: number
  targetName?: string
  ipAddress?: string
  createTime: string
}

export interface AuditLogDetail extends AuditLogItem {
  beforeData?: string
  afterData?: string
  userAgent?: string
}

// ─── API ───

export const authApi = {
  login: (data: { username: string; password: string }) =>
    http.post<never, LoginResponse>('/auth/login', data),
  me: () => http.get<never, { userId: number; userName: string; isSuperAdmin: boolean; roleIds: number[] }>('/auth/me'),
  /** 当前用户的权限与功能树（按角色授权过滤，供动态菜单使用） */
  myPermissions: () =>
    http.get<never, { permissions: unknown[]; featureTree: FeatureNode[] }>('/auth/me/permissions'),
  /** OIDC 外部登录可用性（404 = 未启用） */
  oidcStatus: () => http.get<never, { enabled: boolean; displayName: string; provider: string }>('/auth/oidc/status')
}

export const featureApi = {
  tree: () => http.get<never, FeatureNode[]>('/FeaturePermissions/tree'),
  enabledTree: () => http.get<never, FeatureNode[]>('/FeaturePermissions/tree/enabled'),
  create: (data: FeaturePayload) => http.post<never, { id: number }>('/FeaturePermissions', data),
  update: (id: number, data: FeaturePayload) => http.put(`/FeaturePermissions/${id}`, { id, ...data }),
  remove: (id: number) => http.delete(`/FeaturePermissions/${id}`),
  updateSort: (id: number, sortOrder: number, parentId?: number | null) =>
    http.patch(`/FeaturePermissions/${id}/sort`, { id, sortOrder, parentId })
}

export const userApi = {
  list: (params: Record<string, unknown>) => http.get<never, UserPage>('/Users', { params }),
  create: (data: Record<string, unknown>) => http.post<never, { id: number }>('/Users', data),
  update: (id: number, data: Record<string, unknown>) => http.put(`/Users/${id}`, { id, ...data }),
  remove: (id: number) => http.delete(`/Users/${id}`),
  toggleStatus: (id: number) => http.patch<never, { isEnabled: boolean }>(`/Users/${id}/status`),
  resetPassword: (id: number, newPassword: string) =>
    http.patch(`/Users/${id}/password/reset`, { userId: id, newPassword }),
  assignRoles: (id: number, roleIds: number[]) =>
    http.put(`/Users/${id}/roles`, { userId: id, roleIds }),
  getUserRoles: (id: number) => http.get<never, { roleIds: number[] }>(`/Users/${id}/roles`)
}

export const roleApi = {
  list: (params: Record<string, unknown>) => http.get<never, { items: RoleListItem[]; totalCount: number }>('/Roles', { params }),
  all: () => http.get<never, RoleListItem[]>('/Roles/all'),
  create: (data: Record<string, unknown>) => http.post<never, { id: number }>('/Roles', data),
  update: (id: number, data: Record<string, unknown>) => http.put(`/Roles/${id}`, { id, ...data }),
  remove: (id: number) => http.delete(`/Roles/${id}`)
}

// ─── 角色授权 ───

export interface ApiPermissionItem {
  id: number
  apiCode: string
  apiName: string
  endpoint: string
  httpMethod: string
  groupId?: number | null
}

export interface RoleApiPermissions {
  apiPermissionIds: number[]
  apiGroupIds: number[]
}

export interface DataDimensionItem {
  id: number
  dimensionCode: string
  dimensionName: string
  description?: string
  sortOrder?: number
}

export interface RoleDataScope {
  dimensionId: number
  dimensionCode: string
  dimensionName: string
  scopeFlag?: string | null // null-自定义 ALL-全部 SELF-仅自己
  scopeIds: number[]
}

export interface DataScopeItem {
  id: number
  scopeCode?: string
  scopeName: string
  parentId?: number | null
}

export const rolePermApi = {
  getApiPermissions: (roleId: number) =>
    http.get<never, RoleApiPermissions>(`/Roles/${roleId}/api-permissions`),
  assignApiPermissions: (roleId: number, apiPermissionIds: number[]) =>
    http.put(`/Roles/${roleId}/api-permissions`, { roleId, apiPermissionIds }),
  getFeaturePermissions: (roleId: number) =>
    http.get<never, { featurePermissionIds: number[] }>(`/Roles/${roleId}/feature-permissions`),
  assignFeaturePermissions: (roleId: number, featurePermissionIds: number[]) =>
    http.put(`/Roles/${roleId}/feature-permissions`, { roleId, featurePermissionIds }),
  getDataScopes: (roleId: number) =>
    http.get<never, RoleDataScope[]>(`/Roles/${roleId}/data-scopes`),
  assignDataScopes: (roleId: number, dataScopeConfigs: { dimensionId: number; scopeFlag?: string | null; scopeIds: number[] }[]) =>
    http.put(`/Roles/${roleId}/data-scopes`, { roleId, dataScopeConfigs })
}

export const auditApi = {
  list: (params: Record<string, unknown>) =>
    http.get<never, { items: AuditLogItem[]; totalCount: number }>('/AuditLogs', { params }),
  detail: (id: number) => http.get<never, AuditLogDetail>(`/AuditLogs/${id}`)
}

// ─── 点子库 ───

export interface IdeaListItem {
  id: number
  title: string
  tags?: string
  status: number // 0 灵感 1 进行中 2 已实现 3 搁置
  createTime: string
  modifyTime: string
}

export interface IdeaDetail extends IdeaListItem {
  content: string
}

export const ideaApi = {
  list: (params: Record<string, unknown>) =>
    http.get<never, { items: IdeaListItem[]; totalCount: number }>('/Ideas', { params }),
  detail: (id: number) => http.get<never, IdeaDetail>(`/Ideas/${id}`),
  create: (data: Record<string, unknown>) => http.post<never, { id: number }>('/Ideas', data),
  update: (id: number, data: Record<string, unknown>) => http.put(`/Ideas/${id}`, { id, ...data }),
  remove: (id: number) => http.delete(`/Ideas/${id}`)
}

// ─── 待办中心 ───

export interface TodoItem {
  id: number
  title: string
  description?: string
  status: number // 0 待办 1 进行中 2 已完成 3 已取消
  priority: number // 0 低 1 中 2 高
  dueAt?: string
  isOverdue: boolean
  completedAt?: string
  createTime: string
}

export const todoApi = {
  list: (params: Record<string, unknown>) =>
    http.get<never, { items: TodoItem[]; totalCount: number }>('/Todos', { params }),
  create: (data: Record<string, unknown>) => http.post<never, { id: number }>('/Todos', data),
  update: (id: number, data: Record<string, unknown>) => http.put(`/Todos/${id}`, { id, ...data }),
  complete: (id: number) => http.post(`/Todos/${id}/complete`),
  reopen: (id: number) => http.post(`/Todos/${id}/reopen`),
  remove: (id: number) => http.delete(`/Todos/${id}`)
}

// ─── 数据维度（数据权限候选）───

export const dimensionApi = {
  list: (params: Record<string, unknown>) =>
    http.get<never, { items: DataDimensionItem[]; totalCount: number }>('/DataDimensions', { params }),
  create: (data: Record<string, unknown>) => http.post<never, { id: number }>('/DataDimensions', data),
  update: (id: number, data: Record<string, unknown>) => http.put(`/DataDimensions/${id}`, { id, ...data }),
  remove: (id: number) => http.delete(`/DataDimensions/${id}`),
  scopes: (dimensionId: number, params?: Record<string, unknown>) =>
    http.get<never, { items: DataScopeItem[]; totalCount: number }>(
      `/DataDimensions/${dimensionId}/scopes`, { params }),
  createScope: (dimensionId: number, data: Record<string, unknown>) =>
    http.post(`/DataDimensions/${dimensionId}/scopes`, { dimensionId, ...data }),
  updateScope: (scopeId: number, data: Record<string, unknown>) =>
    http.put(`/DataDimensions/scopes/${scopeId}`, data),
  removeScope: (scopeId: number) => http.delete(`/DataDimensions/scopes/${scopeId}`)
}
