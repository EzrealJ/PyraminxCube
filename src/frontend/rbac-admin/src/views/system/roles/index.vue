<template>
  <a-card title="角色管理">
    <a-space style="margin-bottom: 16px">
      <a-button type="primary" @click="openCreate">新增角色</a-button>
      <a-button @click="reload">刷新</a-button>
    </a-space>

    <a-table
      :columns="columns"
      :data-source="items"
      row-key="id"
      :loading="loading"
      :pagination="{ total: totalCount, pageSize, current: pageIndex, onChange: onPageChange }"
      size="middle"
    >
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'status'">
          <a-tag :color="record.status === 1 ? 'green' : 'red'">{{ record.status === 1 ? '启用' : '禁用' }}</a-tag>
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a @click="openEdit(record)">编辑</a>
            <a-popconfirm title="确认删除该角色？" @confirm="onDelete(record.id)">
              <a style="color: #ff4d4f">删除</a>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="modalOpen" :title="editingId ? '编辑角色' : '新增角色'" @ok="onSave" :confirm-loading="saving">
      <a-form layout="vertical">
        <a-form-item v-if="!editingId" label="角色编码" required>
          <a-input v-model:value="form.roleCode" placeholder="如 ops_manager" />
        </a-form-item>
        <a-form-item label="角色名称" required>
          <a-input v-model:value="form.roleName" />
        </a-form-item>
        <a-form-item label="描述">
          <a-textarea v-model:value="form.description" :rows="2" />
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { message } from 'ant-design-vue'
import { roleApi, type RoleListItem } from '@/api'

const loading = ref(false)
const saving = ref(false)
const items = ref<RoleListItem[]>([])
const totalCount = ref(0)
const pageIndex = ref(1)
const pageSize = ref(20)

const modalOpen = ref(false)
const editingId = ref<number | null>(null)
const form = ref({ roleCode: '', roleName: '', description: '' })

const columns = [
  { title: '角色编码', dataIndex: 'roleCode', key: 'roleCode' },
  { title: '角色名称', dataIndex: 'roleName', key: 'roleName' },
  { title: '描述', dataIndex: 'description', key: 'description' },
  { title: '状态', key: 'status', width: 80 },
  { title: '创建时间', dataIndex: 'createdTime', key: 'createdTime', width: 170 },
  { title: '操作', key: 'action', width: 140 }
]

onMounted(reload)

async function reload() {
  loading.value = true
  try {
    const page = await roleApi.list({ pageIndex: pageIndex.value, pageSize: pageSize.value })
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

function openCreate() {
  editingId.value = null
  form.value = { roleCode: '', roleName: '', description: '' }
  modalOpen.value = true
}

function openEdit(record: RoleListItem) {
  editingId.value = record.id
  form.value = { roleCode: record.roleCode, roleName: record.roleName, description: record.description ?? '' }
  modalOpen.value = true
}

async function onSave() {
  saving.value = true
  try {
    if (editingId.value) {
      await roleApi.update(editingId.value, { roleName: form.value.roleName, description: form.value.description || null })
      message.success('角色已更新')
    } else {
      await roleApi.create({
        roleCode: form.value.roleCode,
        roleName: form.value.roleName,
        description: form.value.description || null
      })
      message.success('角色已创建')
    }
    modalOpen.value = false
    await reload()
  } finally {
    saving.value = false
  }
}

async function onDelete(id: number) {
  await roleApi.remove(id)
  message.success('角色已删除')
  await reload()
}
</script>
