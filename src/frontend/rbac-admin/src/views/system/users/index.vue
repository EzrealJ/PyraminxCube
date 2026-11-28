<template>
  <a-card title="用户管理">
    <a-form layout="inline" style="margin-bottom: 16px" @submit.prevent="reload">
      <a-form-item label="用户名">
        <a-input v-model:value="query.username" placeholder="包含匹配" allow-clear style="width: 160px" />
      </a-form-item>
      <a-form-item>
        <a-button type="primary" html-type="submit" @click="reload">查询</a-button>
      </a-form-item>
      <a-form-item>
        <a-button type="primary" @click="openCreate">新增用户</a-button>
      </a-form-item>
    </a-form>

    <a-table
      :columns="columns"
      :data-source="items"
      row-key="id"
      :loading="loading"
      :pagination="{
        current: pageIndex,
        pageSize,
        total: totalCount,
        showSizeChanger: true,
        onChange: onPageChange
      }"
      size="middle"
    >
      <template #bodyCell="{ column, record }">
        <template v-if="column.key === 'status'">
          <a-tag :color="record.status === 1 ? 'green' : 'red'">{{ record.status === 1 ? '启用' : '禁用' }}</a-tag>
        </template>
        <template v-else-if="column.key === 'roles'">
          <a-tag v-for="r in record.roles" :key="r.id">{{ r.roleName }}</a-tag>
        </template>
        <template v-else-if="column.key === 'action'">
          <a-space>
            <a @click="openEdit(record)">编辑</a>
            <a @click="onToggle(record)">{{ record.status === 1 ? '禁用' : '启用' }}</a>
            <a @click="openResetPwd(record)">重置密码</a>
            <a @click="openRoles(record)">分配角色</a>
            <a-popconfirm title="确认删除该用户？" @confirm="onDelete(record.id)">
              <a style="color: #ff4d4f">删除</a>
            </a-popconfirm>
          </a-space>
        </template>
      </template>
    </a-table>

    <a-modal v-model:open="userModalOpen" :title="editingId ? '编辑用户' : '新增用户'" @ok="onSaveUser" :confirm-loading="saving">
      <a-form layout="vertical">
        <a-form-item v-if="!editingId" label="用户名" required>
          <a-input v-model:value="userForm.username" />
        </a-form-item>
        <a-form-item label="邮箱" required>
          <a-input v-model:value="userForm.email" />
        </a-form-item>
        <a-form-item v-if="!editingId" label="初始密码" required>
          <a-input-password v-model:value="userForm.password" />
        </a-form-item>
        <a-form-item label="昵称">
          <a-input v-model:value="userForm.nickname" />
        </a-form-item>
        <a-form-item label="手机号">
          <a-input v-model:value="userForm.phoneNumber" />
        </a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="pwdModalOpen" title="重置密码" @ok="onResetPwd" :confirm-loading="saving">
      <a-form layout="vertical">
        <a-form-item label="新密码" required help="至少 8 位，含大小写字母与数字">
          <a-input-password v-model:value="newPassword" />
        </a-form-item>
      </a-form>
    </a-modal>

    <a-modal v-model:open="rolesModalOpen" title="分配角色" @ok="onAssignRoles" :confirm-loading="saving">
      <a-checkbox-group v-model:value="selectedRoleIds" style="display: flex; flex-direction: column; gap: 8px">
        <a-checkbox v-for="r in allRoles" :key="r.id" :value="r.id">{{ r.roleName }}（{{ r.roleCode }}）</a-checkbox>
      </a-checkbox-group>
    </a-modal>
  </a-card>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { message } from 'ant-design-vue'
import { roleApi, userApi, type UserListItem } from '@/api'

const loading = ref(false)
const saving = ref(false)
const items = ref<UserListItem[]>([])
const totalCount = ref(0)
const pageIndex = ref(1)
const pageSize = ref(20)
const query = ref({ username: '' })

const userModalOpen = ref(false)
const editingId = ref<number | null>(null)
const userForm = ref({ username: '', email: '', password: '', nickname: '', phoneNumber: '' })

const pwdModalOpen = ref(false)
const pwdTargetId = ref(0)
const newPassword = ref('')

const rolesModalOpen = ref(false)
const rolesTargetId = ref(0)
const allRoles = ref<{ id: number; roleCode: string; roleName: string }[]>([])
const selectedRoleIds = ref<number[]>([])

const columns = [
  { title: '用户名', dataIndex: 'username', key: 'username' },
  { title: '邮箱', dataIndex: 'email', key: 'email' },
  { title: '昵称', dataIndex: 'nickname', key: 'nickname' },
  { title: '角色', key: 'roles' },
  { title: '状态', key: 'status', width: 80 },
  { title: '创建时间', dataIndex: 'createdTime', key: 'createdTime', width: 170 },
  { title: '操作', key: 'action', width: 280 }
]

onMounted(reload)

async function reload() {
  loading.value = true
  try {
    const page = await userApi.list({
      username: query.value.username || undefined,
      pageIndex: pageIndex.value,
      pageSize: pageSize.value
    })
    items.value = page.items
    totalCount.value = page.totalCount
  } finally {
    loading.value = false
  }
}

function onPageChange(page: number, size: number) {
  pageIndex.value = page
  pageSize.value = size
  void reload()
}

function openCreate() {
  editingId.value = null
  userForm.value = { username: '', email: '', password: '', nickname: '', phoneNumber: '' }
  userModalOpen.value = true
}

function openEdit(record: UserListItem) {
  editingId.value = record.id
  userForm.value = {
    username: record.username,
    email: record.email,
    password: '',
    nickname: record.nickname ?? '',
    phoneNumber: ''
  }
  userModalOpen.value = true
}

async function onSaveUser() {
  saving.value = true
  try {
    if (editingId.value) {
      await userApi.update(editingId.value, {
        email: userForm.value.email,
        nickname: userForm.value.nickname || null
      })
      message.success('用户已更新')
    } else {
      await userApi.create({
        username: userForm.value.username,
        email: userForm.value.email,
        password: userForm.value.password,
        nickname: userForm.value.nickname || null,
        phoneNumber: userForm.value.phoneNumber || null
      })
      message.success('用户已创建')
    }
    userModalOpen.value = false
    await reload()
  } finally {
    saving.value = false
  }
}

async function onToggle(record: UserListItem) {
  const result = await userApi.toggleStatus(record.id)
  message.success(result.isEnabled ? '已启用' : '已禁用')
  await reload()
}

function openResetPwd(record: UserListItem) {
  pwdTargetId.value = record.id
  newPassword.value = ''
  pwdModalOpen.value = true
}

async function onResetPwd() {
  saving.value = true
  try {
    await userApi.resetPassword(pwdTargetId.value, newPassword.value)
    message.success('密码已重置')
    pwdModalOpen.value = false
  } finally {
    saving.value = false
  }
}

async function openRoles(record: UserListItem) {
  rolesTargetId.value = record.id
  allRoles.value = await roleApi.all()
  const current = await userApi.getUserRoles(record.id)
  selectedRoleIds.value = current.roleIds
  rolesModalOpen.value = true
}

async function onAssignRoles() {
  saving.value = true
  try {
    await userApi.assignRoles(rolesTargetId.value, selectedRoleIds.value)
    message.success('角色已分配')
    rolesModalOpen.value = false
    await reload()
  } finally {
    saving.value = false
  }
}

async function onDelete(id: number) {
  await userApi.remove(id)
  message.success('用户已删除')
  await reload()
}
</script>
