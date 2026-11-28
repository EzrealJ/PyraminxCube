<template>
  <a-card title="操作日志">
    <a-form layout="inline" style="margin-bottom: 16px" @submit.prevent="reload">
      <a-form-item label="模块">
        <a-select v-model:value="query.module" allow-clear placeholder="全部" style="width: 120px">
          <a-select-option value="USER">USER</a-select-option>
          <a-select-option value="ROLE">ROLE</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="动作">
        <a-select v-model:value="query.action" allow-clear placeholder="全部" style="width: 160px">
          <a-select-option v-for="a in actions" :key="a" :value="a">{{ a }}</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="操作者">
        <a-input v-model:value="query.username" allow-clear style="width: 140px" />
      </a-form-item>
      <a-form-item label="时间范围">
        <a-range-picker v-model:value="timeRange" show-time />
      </a-form-item>
      <a-form-item>
        <a-button type="primary" html-type="submit" @click="reload">查询</a-button>
      </a-form-item>
    </a-form>

    <a-table
      :columns="columns"
      :data-source="items"
      row-key="id"
      :loading="loading"
      :pagination="{ total: totalCount, pageSize, current: pageIndex, onChange: onPageChange }"
      size="middle"
    >
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'actionCol'">
          <a-tag :color="actionColor(record.action)">{{ record.action }}</a-tag>
        </template>
        <template v-else-if="column.key === 'module'">
          <a-tag>{{ record.module }}</a-tag>
        </template>
        <template v-else-if="column.key === 'action'">
          <a @click="openDetail(record.id)">详情</a>
        </template>
      </template>
    </a-table>

    <a-drawer v-model:open="detailOpen" title="操作日志详情" width="720">
      <a-descriptions v-if="detail" :column="2" bordered size="small">
        <a-descriptions-item label="操作者">{{ detail.username }}（ID {{ detail.userId }}）</a-descriptions-item>
        <a-descriptions-item label="时间">{{ detail.createTime }}</a-descriptions-item>
        <a-descriptions-item label="模块">{{ detail.module }}</a-descriptions-item>
        <a-descriptions-item label="动作">{{ detail.action }}</a-descriptions-item>
        <a-descriptions-item label="目标" :span="2">
          {{ detail.targetType }} / {{ detail.targetName ?? detail.targetId }}
        </a-descriptions-item>
        <a-descriptions-item label="IP">{{ detail.ipAddress }}</a-descriptions-item>
        <a-descriptions-item label="UA">{{ detail.userAgent }}</a-descriptions-item>
      </a-descriptions>

      <template v-if="detail">
        <a-divider>操作后数据</a-divider>
        <pre class="json-block">{{ pretty(detail.afterData) }}</pre>
        <a-divider>操作前数据</a-divider>
        <pre class="json-block">{{ pretty(detail.beforeData) }}</pre>
      </template>
    </a-drawer>
  </a-card>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import dayjs, { type Dayjs } from 'dayjs'
import { auditApi, type AuditLogDetail, type AuditLogItem } from '@/api'

const actions = ['CREATE', 'UPDATE', 'DELETE', 'RESET_PASSWORD', 'TOGGLE_STATUS', 'ASSIGN_ROLES', 'ASSIGN_API_PERMISSIONS', 'ASSIGN_FEATURE_PERMISSIONS', 'ASSIGN_DATA_SCOPES', 'COPY']

const loading = ref(false)
const items = ref<AuditLogItem[]>([])
const totalCount = ref(0)
const pageIndex = ref(1)
const pageSize = ref(20)

const query = ref({ module: undefined as string | undefined, action: undefined as string | undefined, username: '' })
const timeRange = ref<[Dayjs, Dayjs] | null>(null)

const detailOpen = ref(false)
const detail = ref<AuditLogDetail | null>(null)

const columns = [
  { title: '操作者', dataIndex: 'username', key: 'username', width: 110 },
  { title: '模块', key: 'module', width: 90 },
  { title: '动作', key: 'actionCol', width: 200 },
  { title: '目标', key: 'targetName', width: 160 },
  { title: 'IP', dataIndex: 'ipAddress', key: 'ipAddress', width: 140 },
  { title: '时间', dataIndex: 'createTime', key: 'createTime', width: 170 },
  { title: '操作', key: 'action', width: 80 }
]

onMounted(reload)

async function reload() {
  loading.value = true
  try {
    const params: Record<string, unknown> = {
      pageIndex: pageIndex.value,
      pageSize: pageSize.value,
      module: query.value.module || undefined,
      action: query.value.action || undefined,
      username: query.value.username || undefined
    }
    if (timeRange.value) {
      params.startTime = timeRange.value[0].toISOString()
      params.endTime = timeRange.value[1].toISOString()
    }
    const page = await auditApi.list(params)
    items.value = page.items
    totalCount.value = page.totalCount
  } finally {
    loading.value = false
  }
}

function onPageChange(page: number) {
  pageIndex.value = page
  void reload()
}

async function openDetail(id: number) {
  detail.value = await auditApi.detail(id)
  detailOpen.value = true
}

function pretty(json?: string) {
  if (!json) return '（无）'
  try {
    return JSON.stringify(JSON.parse(json), null, 2)
  } catch {
    return json
  }
}

function actionColor(action: string) {
  if (action.includes('DELETE')) return 'red'
  if (action.includes('CREATE') || action.includes('COPY')) return 'green'
  if (action.includes('ASSIGN')) return 'blue'
  return 'orange'
}

// 避免 dayjs 未使用告警（时间范围组件类型引用）
void dayjs
</script>

<style scoped>
.json-block {
  background: #f6f6f6;
  border: 1px solid #eee;
  border-radius: 6px;
  padding: 12px;
  max-height: 320px;
  overflow: auto;
  font-size: 12px;
}
</style>
