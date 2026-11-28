<template>
  <a-card title="菜单管理" :loading="loading">
    <a-space style="margin-bottom: 16px">
      <a-button type="primary" @click="openCreate()">新增</a-button>
      <a-button @click="load">刷新</a-button>
    </a-space>

    <a-table
      :columns="columns"
      :data-source="tree"
      row-key="id"
      :pagination="false"
      size="middle"
    >
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'featureType'">
          <a-tag :color="typeColor(record.featureType)">{{ typeName(record.featureType) }}</a-tag>
        </template>
        <template v-else-if="column.key === 'status'">
          <a-tag :color="record.status === 1 ? 'green' : 'red'">{{ record.status === 1 ? '启用' : '禁用' }}</a-tag>
        </template>
        <template v-else-if="column.key === 'isHidden'">
          <a-tag :color="record.isHidden ? 'orange' : 'default'">{{ record.isHidden ? '隐藏' : '显示' }}</a-tag>
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a @click="openCreate(record)">新增子级</a>
            <a @click="openEdit(record)">编辑</a>
            <a-popconfirm title="确认删除该菜单及其权限配置？" @confirm="onDelete(record.id)">
              <a style="color: #ff4d4f">删除</a>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="modalOpen" :title="editingId ? '编辑菜单' : '新增菜单'" @ok="onSave" :confirm-loading="saving">
      <a-form layout="vertical">
        <a-form-item label="类型" required>
          <a-select v-model:value="form.featureType" :disabled="!!editingId">
            <a-select-option :value="1">模块</a-select-option>
            <a-select-option :value="2">页面</a-select-option>
            <a-select-option :value="3">按钮</a-select-option>
          </a-select>
        </a-form-item>
        <a-form-item v-if="!editingId" label="编码" required>
          <a-input v-model:value="form.featureCode" placeholder="如 rbac:users" />
        </a-form-item>
        <a-form-item label="名称" required>
          <a-input v-model:value="form.featureName" placeholder="如 用户管理" />
        </a-form-item>
        <a-form-item label="父级">
          <a-tree-select
            v-model:value="form.parentId"
            :tree-data="parentOptions"
            placeholder="不选则为顶级"
            allow-clear
            tree-default-expand-all
            :field-names="{ children: 'children', label: 'featureName', value: 'id' }"
          />
        </a-form-item>
        <a-form-item label="路由路径（页面）">
          <a-input v-model:value="form.path" placeholder="如 /system/users" />
        </a-form-item>
        <a-form-item label="组件路径（页面）">
          <a-input v-model:value="form.component" placeholder="如 system/users/index" />
        </a-form-item>
        <a-form-item label="图标">
          <a-input v-model:value="form.icon" placeholder="可选" />
        </a-form-item>
        <a-form-item label="排序号">
          <a-input-number v-model:value="form.sortOrder" :min="0" />
        </a-form-item>
        <a-form-item label="状态">
          <a-switch v-model:checked="statusEnabled" checked-children="启用" un-checked-children="禁用" />
        </a-form-item>
        <a-form-item label="隐藏">
          <a-switch v-model:checked="form.isHidden" checked-children="隐藏" un-checked-children="显示" />
        </a-form-item>
        <a-form-item label="描述">
          <a-textarea v-model:value="form.description" :rows="2" />
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { message } from 'ant-design-vue'
import { featureApi, type FeatureNode, type FeaturePayload } from '@/api'

const loading = ref(false)
const saving = ref(false)
const tree = ref<FeatureNode[]>([])
const modalOpen = ref(false)
const editingId = ref<number | null>(null)
const statusEnabled = ref(true)

const emptyForm = () => ({
  featureCode: '',
  featureName: '',
  featureType: 2 as number,
  parentId: undefined as number | null | undefined,
  path: '',
  component: '',
  icon: '',
  sortOrder: 0,
  isHidden: false,
  description: ''
})
const form = ref(emptyForm())

const columns = [
  { title: '名称', dataIndex: 'featureName', key: 'featureName' },
  { title: '编码', dataIndex: 'featureCode', key: 'featureCode' },
  { title: '类型', key: 'featureType', width: 90 },
  { title: '路由', dataIndex: 'path', key: 'path' },
  { title: '组件', dataIndex: 'component', key: 'component' },
  { title: '排序', dataIndex: 'sortOrder', key: 'sortOrder', width: 70 },
  { title: '状态', key: 'status', width: 80 },
  { title: '可见', key: 'isHidden', width: 80 },
  { title: '操作', key: 'action', width: 180 }
]

const parentOptions = computed(() => tree.value)

onMounted(load)

async function load() {
  loading.value = true
  try {
    tree.value = await featureApi.tree()
  } finally {
    loading.value = false
  }
}

function openCreate(parent?: FeatureNode) {
  editingId.value = null
  form.value = emptyForm()
  if (parent) {
    form.value.parentId = parent.id
    form.value.featureType = parent.featureType === 1 ? 2 : 3
  }
  statusEnabled.value = true
  modalOpen.value = true
}

function openEdit(record: FeatureNode) {
  editingId.value = record.id
  form.value = {
    featureCode: record.featureCode,
    featureName: record.featureName,
    featureType: record.featureType,
    parentId: null,
    path: record.path ?? '',
    component: record.component ?? '',
    icon: record.icon ?? '',
    sortOrder: record.sortOrder,
    isHidden: record.isHidden,
    description: ''
  }
  statusEnabled.value = record.status === 1
  modalOpen.value = true
}

async function onSave() {
  saving.value = true
  try {
    const payload: FeaturePayload = {
      featureName: form.value.featureName,
      featureType: form.value.featureType,
      parentId: form.value.parentId ?? null,
      path: form.value.path || null,
      component: form.value.component || null,
      icon: form.value.icon || null,
      sortOrder: form.value.sortOrder ?? 0,
      status: statusEnabled.value ? 1 : 0,
      isHidden: form.value.isHidden,
      description: form.value.description || null
    }
    if (editingId.value) {
      await featureApi.update(editingId.value, payload)
      message.success('菜单已更新')
    } else {
      payload.featureCode = form.value.featureCode
      await featureApi.create(payload)
      message.success('菜单已创建')
    }
    modalOpen.value = false
    await load()
  } finally {
    saving.value = false
  }
}

async function onDelete(id: number) {
  await featureApi.remove(id)
  message.success('菜单已删除')
  await load()
}

function typeName(type: number) {
  return ({ 1: '模块', 2: '页面', 3: '按钮' } as Record<number, string>)[type] ?? String(type)
}

function typeColor(type: number) {
  return ({ 1: 'blue', 2: 'green', 3: 'purple' } as Record<number, string>)[type] ?? 'default'
}
</script>
