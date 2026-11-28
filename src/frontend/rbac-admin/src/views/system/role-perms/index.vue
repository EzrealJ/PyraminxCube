<template>
  <a-row :gutter="16">
    <a-col :span="6">
      <a-card title="角色" size="small">
        <a-spin :spinning="rolesLoading">
          <a-menu v-model:selected-keys="selectedRoleKeys" mode="inline" @click="onSelectRole">
            <a-menu-item v-for="r in roles" :key="r.id">
              <span>{{ r.roleName }}</span>
              <span class="role-code">{{ r.roleCode }}</span>
            </a-menu-item>
          </a-menu>
        </a-spin>
      </a-card>
    </a-col>

    <a-col :span="18">
      <a-card size="small">
        <template #title>
          授权配置 — {{ currentRole?.roleName ?? '请选择角色' }}
        </template>
        <a-empty v-if="!currentRole" description="先在左侧选择一个角色" />
        <a-tabs v-else v-model:active-key="activeTab" @tab-click="onTabClick">
          <!-- API 权限 -->
          <a-tab-pane key="api" tab="API 权限">
            <a-space style="margin-bottom: 12px">
              <a-button type="primary" :loading="saving" @click="saveApi">保存 API 权限</a-button>
              <span class="hint">勾选该角色可调用的接口</span>
            </a-space>
            <a-table
              :columns="apiColumns"
              :data-source="apiList"
              row-key="id"
              size="small"
              :loading="apiLoading"
              :pagination="{ pageSize: 15 }"
              :row-selection="{ selectedRowKeys: apiSelected, onChange: (k: any) => (apiSelected = k) }"
            >
              <template #bodyCell="{ column, record }">
                <template v-if="column.key === 'method'">
                  <a-tag :color="methodColor(record.httpMethod)">{{ record.httpMethod }}</a-tag>
                </template>
              </template>
            </a-table>
          </a-tab-pane>

          <!-- 功能权限 -->
          <a-tab-pane key="feature" tab="功能权限（菜单）">
            <a-space style="margin-bottom: 12px">
              <a-button type="primary" :loading="saving" @click="saveFeature">保存功能权限</a-button>
              <span class="hint">勾选该角色可见的菜单与按钮</span>
            </a-space>
            <a-spin :spinning="featureLoading">
              <a-tree
                v-if="featureTree.length"
                v-model:checked-keys="featureChecked"
                :tree-data="featureTree"
                checkable
                default-expand-all
                :field-names="{ children: 'children', label: 'featureName', value: 'id' }"
              />
              <a-empty v-else description="暂无菜单数据，请先在菜单管理中建立" />
            </a-spin>
          </a-tab-pane>

          <!-- 数据范围 -->
          <a-tab-pane key="scope" tab="数据范围">
            <a-space style="margin-bottom: 12px">
              <a-button type="primary" :loading="saving" @click="saveScopes">保存数据范围</a-button>
              <span class="hint">按数据维度配置该角色可见的数据边界</span>
            </a-space>
            <a-spin :spinning="scopeLoading">
              <a-table :columns="scopeColumns" :data-source="scopeRows" row-key="dimensionId" size="small" :pagination="false">
                <template #bodyCell="{ column, record }">
                  <template v-if="column.key === 'flag'">
                    <a-radio-group v-model:value="record.flag" size="small" @change="onScopeFlagChange(record)">
                      <a-radio-button value="ALL">全部</a-radio-button>
                      <a-radio-button value="SELF">仅自己</a-radio-button>
                      <a-radio-button :value="null">自定义</a-radio-button>
                    </a-radio-group>
                  </template>
                  <template v-else-if="column.key === 'ids'">
                    <a-select
                      v-if="record.flag === null"
                      v-model:value="record.ids"
                      mode="multiple"
                      placeholder="选择可见范围"
                      style="width: 100%"
                      :options="record.scopeOptions"
                      :field-names="{ label: 'scopeName', value: 'id' }"
                      :loading="record.scopesLoading"
                    />
                    <span v-else class="hint">—</span>
                  </template>
                </template>
              </a-table>
              <a-empty v-if="!scopeRows.length && !scopeLoading" description="暂无数据维度，请先建立维度" />
            </a-spin>
          </a-tab-pane>
        </a-tabs>
      </a-card>
    </a-col>
  </a-row>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { message } from 'ant-design-vue'
import http from '@/api/http'
import {
  dimensionApi,
  featureApi,
  roleApi,
  rolePermApi,
  type ApiPermissionItem,
  type FeatureNode,
  type RoleDataScope,
  type RoleListItem
} from '@/api'

const roles = ref<RoleListItem[]>([])
const rolesLoading = ref(false)
const selectedRoleKeys = ref<number[]>([])
const currentRole = computed(() => roles.value.find(r => r.id === selectedRoleKeys.value[0]))
const activeTab = ref('api')

const saving = ref(false)

// ── API 权限 ──
const apiLoading = ref(false)
const apiList = ref<ApiPermissionItem[]>([])
const apiSelected = ref<number[]>([])
const apiColumns = [
  { title: '方法', key: 'method', width: 90 },
  { title: '名称', dataIndex: 'apiName', key: 'apiName' },
  { title: '编码', dataIndex: 'apiCode', key: 'apiCode' },
  { title: '路径', dataIndex: 'endpoint', key: 'endpoint' }
]

// ── 功能权限 ──
const featureLoading = ref(false)
const featureTree = ref<FeatureNode[]>([])
const featureChecked = ref<number[]>([])

// ── 数据范围 ──
const scopeLoading = ref(false)
const scopeColumns = [
  { title: '维度', dataIndex: 'dimensionName', key: 'dimensionName', width: 140 },
  { title: '编码', dataIndex: 'dimensionCode', key: 'dimensionCode', width: 120 },
  { title: '范围', key: 'flag', width: 280 },
  { title: '自定义明细', key: 'ids' }
]
interface ScopeRow {
  dimensionId: number
  dimensionCode: string
  dimensionName: string
  flag: string | null
  ids: number[]
  scopeOptions: { id: number; scopeName: string }[]
  scopesLoading: boolean
}
const scopeRows = ref<ScopeRow[]>([])

onMounted(async () => {
  rolesLoading.value = true
  try {
    const page = await roleApi.list({ pageIndex: 1, pageSize: 100 })
    roles.value = page.items
    if (page.items.length) {
      selectedRoleKeys.value = [page.items[0].id]
      await loadTab('api')
    }
  } finally {
    rolesLoading.value = false
  }
})

async function onSelectRole({ key }: { key: number }) {
  selectedRoleKeys.value = [key]
  await loadTab(activeTab.value)
}

async function onTabClick(key: unknown) {
  await loadTab(key as string)
}

async function loadTab(tab: string) {
  if (!currentRole.value) return
  const roleId = currentRole.value.id
  if (tab === 'api') {
    apiLoading.value = true
    try {
      const [list, assigned] = await Promise.all([
        httpGetAllApis(),
        rolePermApi.getApiPermissions(roleId)
      ])
      apiList.value = list
      apiSelected.value = assigned.apiPermissionIds.filter(id => list.some(a => a.id === id))
    } finally {
      apiLoading.value = false
    }
  } else if (tab === 'feature') {
    featureLoading.value = true
    try {
      const [tree, assigned] = await Promise.all([
        featureApi.tree(),
        rolePermApi.getFeaturePermissions(roleId)
      ])
      featureTree.value = tree
      featureChecked.value = assigned.featurePermissionIds
    } finally {
      featureLoading.value = false
    }
  } else if (tab === 'scope') {
    scopeLoading.value = true
    try {
      const [dims, assigned] = await Promise.all([
        dimensionApi.list({ pageIndex: 1, pageSize: 100 }),
        rolePermApi.getDataScopes(roleId)
      ])
      const assignedMap = new Map<number, RoleDataScope>(assigned.map(a => [a.dimensionId, a]))
      scopeRows.value = dims.items.map(d => {
        const a = assignedMap.get(d.id)
        return {
          dimensionId: d.id,
          dimensionCode: d.dimensionCode,
          dimensionName: d.dimensionName,
          flag: a ? a.scopeFlag ?? null : 'SELF',
          ids: a?.scopeIds ?? [],
          scopeOptions: [],
          scopesLoading: false
        }
      })
    } finally {
      scopeLoading.value = false
    }
  }
}

/** API 候选较多，一次拉全（pageSize 500，超过再翻页拼合） */
async function httpGetAllApis(): Promise<ApiPermissionItem[]> {
  const pageSize = 500
  const page1 = await http.get<never, { items: ApiPermissionItem[]; totalCount: number }>('/ApiPermissions', {
    params: { pageIndex: 1, pageSize }
  })
  if (page1.totalCount <= pageSize) return page1.items
  const rest = await Promise.all(
    Array.from({ length: Math.ceil(page1.totalCount / pageSize) - 1 }, (_, i) =>
      http.get<never, { items: ApiPermissionItem[]; totalCount: number }>(
        `/ApiPermissions?pageIndex=${i + 2}&pageSize=${pageSize}`
      ).then(p => p.items)
    )
  )
  return [...page1.items, ...rest.flat()]
}

async function saveApi() {
  if (!currentRole.value) return
  saving.value = true
  try {
    await rolePermApi.assignApiPermissions(currentRole.value.id, apiSelected.value)
    message.success('API 权限已保存')
  } finally {
    saving.value = false
  }
}

async function saveFeature() {
  if (!currentRole.value) return
  saving.value = true
  try {
    await rolePermApi.assignFeaturePermissions(currentRole.value.id, featureChecked.value)
    message.success('功能权限已保存')
  } finally {
    saving.value = false
  }
}

async function saveScopes() {
  if (!currentRole.value) return
  saving.value = true
  try {
    // 自定义范围需要拉取 scope 候选的 id 已在 ids 中；flag=自定义但未选明细时按 SELF 兜底
    const configs = scopeRows.value.map(r => ({
      dimensionId: r.dimensionId,
      scopeFlag: r.flag,
      scopeIds: r.flag === null ? r.ids : []
    }))
    await rolePermApi.assignDataScopes(currentRole.value.id, configs)
    message.success('数据范围已保存')
  } finally {
    saving.value = false
  }
}

/** 切到"自定义"时懒加载该维度的范围值候选 */
async function onScopeFlagChange(record: ScopeRow) {
  if (record.flag === null && !record.scopeOptions.length && !record.scopesLoading) {
    record.scopesLoading = true
    try {
      const page = await dimensionApi.scopes(record.dimensionId, { pageIndex: 1, pageSize: 200 })
      record.scopeOptions = page.items
    } finally {
      record.scopesLoading = false
    }
  }
}

function methodColor(method: string) {
  return ({ GET: 'blue', POST: 'green', PUT: 'orange', DELETE: 'red', PATCH: 'purple' } as Record<string, string>)[method] ?? 'default'
}
</script>

<style scoped>
.role-code {
  display: block;
  font-size: 12px;
  color: #999;
}
.hint {
  color: #999;
  font-size: 12px;
}
</style>
