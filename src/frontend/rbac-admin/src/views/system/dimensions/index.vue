<template>
  <a-row :gutter="16">
    <!-- 左:维度列表 -->
    <a-col :span="9">
      <a-card size="small" title="数据维度">
        <template #extra>
          <a-button type="primary" size="small" @click="openDimCreate">新增</a-button>
        </template>
        <a-spin :spinning="dimLoading">
          <a-menu v-model:selected-keys="selectedDimKeys" mode="inline" @click="onSelectDim">
            <a-menu-item v-for="d in dims" :key="d.id">
              <span>{{ d.dimensionName }}</span>
              <span class="dim-code">{{ d.dimensionCode }}</span>
            </a-menu-item>
          </a-menu>
          <a-empty v-if="!dims.length && !dimLoading" description="暂无维度" />
        </a-spin>
      </a-card>
    </a-col>

    <!-- 右:范围值管理 -->
    <a-col :span="15">
      <a-card size="small">
        <template #title>
          范围值 — {{ currentDim?.dimensionName ?? '请选择维度' }}
        </template>
        <template #extra>
          <a-space>
            <a-button size="small" :disabled="!currentDim" @click="openScopeCreate">新增范围值</a-button>
            <a-button size="small" danger :disabled="!currentDim" @click="openDimEdit">编辑维度</a-button>
            <a-popconfirm title="删除维度将连同其范围值与角色配置,确认?" @confirm="onDeleteDim">
              <a-button size="small" danger :disabled="!currentDim">删除维度</a-button>
            </a-popconfirm>
          </a-space>
        </template>

        <a-table
          :columns="scopeColumns"
          :data-source="scopes"
          row-key="id"
          size="small"
          :loading="scopeLoading"
          :pagination="false"
        >
          <template #bodyCell="{ column, record }">
            <template v-if="column.key === 'action'">
              <a-space>
                <a @click="openScopeEdit(record)">编辑</a>
                <a-popconfirm title="确认删除该范围值？" @confirm="onDeleteScope(record.id)">
                  <a style="color: #ff4d4f">删除</a>
                </a-popconfirm>
              </a-space>
            </template>
          </template>
        </a-table>
        <a-empty v-if="!currentDim" description="先在左侧选择一个维度" />
      </a-card>
    </a-col>

    <!-- 维度弹窗 -->
    <a-modal v-model:open="dimModalOpen" :title="editingDimId ? '编辑维度' : '新增维度'" @ok="onSaveDim" :confirm-loading="saving">
      <a-form layout="vertical">
        <a-form-item v-if="!editingDimId" label="维度编码" required>
          <a-input v-model:value="dimForm.dimensionCode" placeholder="如 department" />
        </a-form-item>
        <a-form-item label="维度名称" required>
          <a-input v-model:value="dimForm.dimensionName" placeholder="如 部门" />
        </a-form-item>
        <a-form-item label="描述">
          <a-textarea v-model:value="dimForm.description" :rows="2" />
        </a-form-item>
        <a-form-item label="排序号">
          <a-input-number v-model:value="dimForm.sortOrder" :min="0" />
        </a-form-item>
      </a-form>
    </a-modal>

    <!-- 范围值弹窗 -->
    <a-modal v-model:open="scopeModalOpen" :title="editingScopeId ? '编辑范围值' : '新增范围值'" @ok="onSaveScope" :confirm-loading="saving">
      <a-form layout="vertical">
        <a-form-item v-if="!editingScopeId" label="范围值编码" required>
          <a-input v-model:value="scopeForm.scopeCode" placeholder="数字编码，如 101" />
        </a-form-item>
        <a-form-item label="范围值名称" required>
          <a-input v-model:value="scopeForm.scopeName" placeholder="如 研发部" />
        </a-form-item>
      </a-form>
    </a-modal>
  </a-row>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { message } from 'ant-design-vue'
import { dimensionApi, type DataDimensionItem, type DataScopeItem } from '@/api'

const dims = ref<DataDimensionItem[]>([])
const dimLoading = ref(false)
const selectedDimKeys = ref<number[]>([])
const currentDim = computed(() => dims.value.find(d => d.id === selectedDimKeys.value[0]))

const scopes = ref<DataScopeItem[]>([])
const scopeLoading = ref(false)
const saving = ref(false)

const dimModalOpen = ref(false)
const editingDimId = ref<number | null>(null)
const dimForm = ref({ dimensionCode: '', dimensionName: '', description: '', sortOrder: 0 })

const scopeModalOpen = ref(false)
const editingScopeId = ref<number | null>(null)
const scopeForm = ref({ scopeCode: '', scopeName: '' })

const scopeColumns = [
  { title: '范围值编码', dataIndex: 'scopeCode', key: 'scopeCode' },
  { title: '范围值名称', dataIndex: 'scopeName', key: 'scopeName' },
  { title: '操作', key: 'action', width: 130 }
]

onMounted(loadDims)

async function loadDims() {
  dimLoading.value = true
  try {
    const page = await dimensionApi.list({ pageIndex: 1, pageSize: 100 })
    dims.value = page.items
    if (dims.value.length && !selectedDimKeys.value.length) {
      selectedDimKeys.value = [dims.value[0].id]
      await loadScopes()
    }
  } finally {
    dimLoading.value = false
  }
}

async function onSelectDim({ key }: { key: number }) {
  selectedDimKeys.value = [key]
  await loadScopes()
}

async function loadScopes() {
  if (!currentDim.value) return
  scopeLoading.value = true
  try {
    const page = await dimensionApi.scopes(currentDim.value.id, { pageIndex: 1, pageSize: 200 })
    scopes.value = page.items
  } finally {
    scopeLoading.value = false
  }
}

function openDimCreate() {
  editingDimId.value = null
  dimForm.value = { dimensionCode: '', dimensionName: '', description: '', sortOrder: 0 }
  dimModalOpen.value = true
}

function openDimEdit() {
  if (!currentDim.value) return
  editingDimId.value = currentDim.value.id
  dimForm.value = {
    dimensionCode: currentDim.value.dimensionCode,
    dimensionName: currentDim.value.dimensionName,
    description: currentDim.value.description ?? '',
    sortOrder: currentDim.value.sortOrder ?? 0
  }
  dimModalOpen.value = true
}

async function onSaveDim() {
  saving.value = true
  try {
    if (editingDimId.value) {
      await dimensionApi.update(editingDimId.value, {
        dimensionName: dimForm.value.dimensionName,
        description: dimForm.value.description || null,
        sortOrder: dimForm.value.sortOrder
      })
      message.success('维度已更新')
    } else {
      await dimensionApi.create({
        dimensionCode: dimForm.value.dimensionCode,
        dimensionName: dimForm.value.dimensionName,
        description: dimForm.value.description || null,
        sortOrder: dimForm.value.sortOrder
      })
      message.success('维度已创建')
    }
    dimModalOpen.value = false
    await loadDims()
  } finally {
    saving.value = false
  }
}

async function onDeleteDim() {
  if (!currentDim.value) return
  await dimensionApi.remove(currentDim.value.id)
  message.success('维度已删除')
  selectedDimKeys.value = []
  scopes.value = []
  await loadDims()
}

function openScopeCreate() {
  editingScopeId.value = null
  scopeForm.value = { scopeCode: '', scopeName: '' }
  scopeModalOpen.value = true
}

function openScopeEdit(record: DataScopeItem) {
  editingScopeId.value = record.id
  scopeForm.value = { scopeCode: record.scopeCode ?? '', scopeName: record.scopeName }
  scopeModalOpen.value = true
}

async function onSaveScope() {
  if (!currentDim.value) return
  saving.value = true
  try {
    if (editingScopeId.value) {
      await dimensionApi.updateScope(editingScopeId.value, {
        scopeCode: scopeForm.value.scopeCode,
        scopeName: scopeForm.value.scopeName
      })
      message.success('范围值已更新')
    } else {
      await dimensionApi.createScope(currentDim.value.id, {
        scopeCode: scopeForm.value.scopeCode,
        scopeName: scopeForm.value.scopeName
      })
      message.success('范围值已创建')
    }
    scopeModalOpen.value = false
    await loadScopes()
  } finally {
    saving.value = false
  }
}

async function onDeleteScope(scopeId: number) {
  await dimensionApi.removeScope(scopeId)
  message.success('范围值已删除')
  await loadScopes()
}
</script>

<style scoped>
.dim-code {
  display: block;
  font-size: 12px;
  color: #999;
}
</style>
