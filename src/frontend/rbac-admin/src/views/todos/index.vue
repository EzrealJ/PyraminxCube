<template>
  <a-card title="待办中心">
    <a-tabs v-model:active-key="activeStatus" @change="reload">
      <a-tab-pane key="" tab="全部" />
      <a-tab-pane key="0" tab="待办" />
      <a-tab-pane key="1" tab="进行中" />
      <a-tab-pane key="2" tab="已完成" />
      <a-tab-pane key="3" tab="已取消" />
    </a-tabs>

    <a-form layout="inline" style="margin-bottom: 16px" @submit.prevent="reload">
      <a-form-item label="优先级">
        <a-select v-model:value="query.priority" allow-clear placeholder="全部" style="width: 100px">
          <a-select-option :value="2">高</a-select-option>
          <a-select-option :value="1">中</a-select-option>
          <a-select-option :value="0">低</a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="关键字">
        <a-input v-model:value="query.keyword" placeholder="标题/备注" allow-clear style="width: 180px" />
      </a-form-item>
      <a-form-item>
        <a-checkbox v-model:checked="query.overdueOnly">只看逾期</a-checkbox>
      </a-form-item>
      <a-form-item>
        <a-button type="primary" html-type="submit" @click="reload">查询</a-button>
      </a-form-item>
      <a-form-item>
        <a-button type="primary" @click="openEdit(null)">新建待办</a-button>
      </a-form-item>
    </a-form>

    <a-list :loading="loading" :data-source="items" :pagination="{
      total: totalCount,
      pageSize,
      current: pageIndex,
      onChange: onPageChange
    }">
      <template #renderItem="{ item }">
        <a-list-item :class="{ overdue: item.isOverdue }">
          <div class="todo-item">
            <div class="todo-check">
              <a-checkbox
                :checked="item.status === 2"
                @change="item.status === 2 ? onReopen(item) : onComplete(item)"
              />
            </div>
            <div class="todo-main">
              <div class="todo-title">
                <a-tag :color="priorityColor(item.priority)">{{ priorityMap[item.priority] }}</a-tag>
                <span class="title-text" :class="{ done: item.status === 2 }">{{ item.title }}</span>
                <a-tag v-if="item.isOverdue" color="red">已逾期</a-tag>
                <a-tag v-if="item.status === 1" color="orange">进行中</a-tag>
              </div>
              <div class="todo-meta">
                <span v-if="item.dueAt" class="meta-text">到期：{{ formatTime(item.dueAt) }}</span>
                <span v-if="item.completedAt" class="meta-text">完成：{{ formatTime(item.completedAt) }}</span>
                <span class="time">{{ formatTime(item.createTime) }} 创建</span>
              </div>
              <div v-if="item.description" class="todo-desc">{{ item.description }}</div>
            </div>
            <div class="todo-actions">
              <a @click="openEdit(item)">编辑</a>
              <a-popconfirm title="确认删除该待办？" @confirm="onDelete(item.id)">
                <a style="color: #ff4d4f">删除</a>
              </a-popconfirm>
            </div>
          </div>
        </a-list-item>
      </template>
    </a-list>

    <a-modal v-model:open="editorOpen" :title="editingId ? '编辑待办' : '新建待办'" @ok="onSave" :confirm-loading="saving">
      <a-form layout="vertical">
        <a-form-item label="标题" required>
          <a-input v-model:value="form.title" />
        </a-form-item>
        <a-form-item label="备注">
          <a-textarea v-model:value="form.description" :rows="3" />
        </a-form-item>
        <a-form-item label="优先级">
          <a-radio-group v-model:value="form.priority">
            <a-radio-button :value="0">低</a-radio-button>
            <a-radio-button :value="1">中</a-radio-button>
            <a-radio-button :value="2">高</a-radio-button>
          </a-radio-group>
        </a-form-item>
        <a-form-item label="到期时间" help="留空表示无期限">
          <a-date-picker
            v-model:value="dueAt"
            show-time
            style="width: 100%"
            value-format="YYYY-MM-DDTHH:mm:ssZ"
          />
        </a-form-item>
        <a-form-item v-if="editingId" label="状态">
          <a-radio-group v-model:value="form.status">
            <a-radio-button :value="0">待办</a-radio-button>
            <a-radio-button :value="1">进行中</a-radio-button>
            <a-radio-button :value="2">已完成</a-radio-button>
            <a-radio-button :value="3">已取消</a-radio-button>
          </a-radio-group>
        </a-form-item>
      </a-form>
    </a-modal>
  </a-card>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { message } from 'ant-design-vue'
import dayjs, { type Dayjs } from 'dayjs'
import { todoApi, type TodoItem } from '@/api'

const priorityMap: Record<number, string> = { 0: '低', 1: '中', 2: '高' }

const loading = ref(false)
const saving = ref(false)
const activeStatus = ref('')
const items = ref<TodoItem[]>([])
const totalCount = ref(0)
const pageIndex = ref(1)
const pageSize = ref(20)

const query = ref<{ priority?: number; keyword: string; overdueOnly: boolean }>({
  keyword: '',
  overdueOnly: false
})

const editorOpen = ref(false)
const editingId = ref<number | null>(null)
const dueAt = ref<Dayjs | null>(null)
const form = ref({ title: '', description: '', priority: 1, status: 0 })

onMounted(reload)

async function reload() {
  loading.value = true
  try {
    const page = await todoApi.list({
      status: activeStatus.value === '' ? undefined : Number(activeStatus.value),
      priority: query.value.priority,
      keyword: query.value.keyword || undefined,
      overdueOnly: query.value.overdueOnly,
      pageIndex: pageIndex.value,
      pageSize: pageSize.value
    })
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

async function onComplete(item: TodoItem) {
  await todoApi.complete(item.id)
  message.success('已完成')
  await reload()
}

async function onReopen(item: TodoItem) {
  await todoApi.reopen(item.id)
  message.success('已重开')
  await reload()
}

function openEdit(item: TodoItem | null) {
  if (item) {
    editingId.value = item.id
    form.value = {
      title: item.title,
      description: item.description ?? '',
      priority: item.priority,
      status: item.status
    }
    dueAt.value = item.dueAt ? dayjs(item.dueAt) : null
  } else {
    editingId.value = null
    form.value = { title: '', description: '', priority: 1, status: 0 }
    dueAt.value = null
  }
  editorOpen.value = true
}

async function onSave() {
  if (!form.value.title.trim()) {
    message.warning('标题不能为空')
    return
  }
  saving.value = true
  try {
    const payload = {
      title: form.value.title,
      description: form.value.description || null,
      priority: form.value.priority,
      status: form.value.status,
      dueAt: dueAt.value ? dueAt.value.toISOString() : null
    }
    if (editingId.value) {
      await todoApi.update(editingId.value, payload)
      message.success('待办已更新')
    } else {
      await todoApi.create(payload)
      message.success('待办已创建')
    }
    editorOpen.value = false
    await reload()
  } finally {
    saving.value = false
  }
}

async function onDelete(id: number) {
  await todoApi.remove(id)
  message.success('待办已删除')
  await reload()
}

function priorityColor(priority: number) {
  return ({ 0: 'default', 1: 'blue', 2: 'red' } as Record<number, string>)[priority] ?? 'default'
}

function formatTime(time: string) {
  return dayjs(time).format('YYYY-MM-DD HH:mm')
}
</script>

<style scoped>
.todo-item {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  width: 100%;
}
.todo-check {
  padding-top: 4px;
}
.todo-main {
  flex: 1;
  min-width: 0;
}
.todo-title {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.title-text {
  font-weight: 500;
}
.title-text.done {
  text-decoration: line-through;
  color: #999;
}
.todo-meta {
  margin-top: 4px;
  display: flex;
  gap: 12px;
  flex-wrap: wrap;
}
.meta-text,
.time {
  color: #999;
  font-size: 12px;
}
.todo-desc {
  margin-top: 4px;
  color: #666;
  font-size: 13px;
  white-space: pre-wrap;
}
.todo-actions {
  display: flex;
  gap: 12px;
  white-space: nowrap;
}
:deep(.overdue) {
  background: #fff7e6;
}
</style>
