<template>
  <a-card title="点子库">
    <a-form layout="inline" style="margin-bottom: 16px" @submit.prevent="reload">
      <a-form-item label="状态">
        <a-select v-model:value="query.status" allow-clear placeholder="全部" style="width: 110px">
          <a-select-option v-for="(label, value) in statusMap" :key="value" :value="Number(value)">
            {{ label }}
          </a-select-option>
        </a-select>
      </a-form-item>
      <a-form-item label="关键字">
        <a-input v-model:value="query.keyword" placeholder="标题/内容" allow-clear style="width: 200px" />
      </a-form-item>
      <a-form-item label="标签">
        <a-input v-model:value="query.tag" placeholder="包含匹配" allow-clear style="width: 140px" />
      </a-form-item>
      <a-form-item>
        <a-button type="primary" html-type="submit" @click="reload">查询</a-button>
      </a-form-item>
      <a-form-item>
        <a-button type="primary" @click="openEdit(null)">记一条</a-button>
      </a-form-item>
    </a-form>

    <a-list :loading="loading" :data-source="items" :pagination="{
      total: totalCount,
      pageSize,
      current: pageIndex,
      onChange: onPageChange
    }">
      <template #renderItem="{ item }">
        <a-list-item>
          <div class="idea-item">
            <div class="idea-main">
              <div class="idea-title">
                <a-tag :color="statusColor(item.status)">{{ statusMap[item.status] }}</a-tag>
                <span class="title-text" @click="openDetail(item.id)">{{ item.title }}</span>
              </div>
              <div class="idea-meta">
                <a-tag v-for="t in tagList(item.tags)" :key="t" class="tag">{{ t }}</a-tag>
                <span class="time">{{ formatTime(item.modifyTime) }}</span>
              </div>
            </div>
            <div class="idea-actions">
              <a @click="openEdit(item)">编辑</a>
              <a-popconfirm title="确认删除该点子？" @confirm="onDelete(item.id)">
                <a style="color: #ff4d4f">删除</a>
              </a-popconfirm>
            </div>
          </div>
        </a-list-item>
      </template>
    </a-list>

    <a-drawer
      v-model:open="editorOpen"
      :title="editingId ? '编辑点子' : '记一条点子'"
      width="640"
      @close="closeEditor"
    >
      <a-form layout="vertical">
        <a-form-item label="标题" required>
          <a-input v-model:value="form.title" placeholder="一句话概括这个点子" />
        </a-form-item>
        <a-form-item label="内容" help="支持 Markdown">
          <a-textarea v-model:value="form.content" :rows="12" placeholder="展开写：要解决什么问题、怎么做的、为什么值得做" />
        </a-form-item>
        <a-form-item label="标签" help="逗号分隔，如：dotnet,权限">
          <a-input v-model:value="form.tags" />
        </a-form-item>
        <a-form-item label="状态">
          <a-radio-group v-model:value="form.status">
            <a-radio-button v-for="(label, value) in statusMap" :key="value" :value="Number(value)">
              {{ label }}
            </a-radio-button>
          </a-radio-group>
        </a-form-item>
        <a-space>
          <a-button type="primary" :loading="saving" @click="onSave">保存</a-button>
          <a-button @click="closeEditor">取消</a-button>
        </a-space>
      </a-form>
    </a-drawer>
  </a-card>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { message } from 'ant-design-vue'
import dayjs from 'dayjs'
import { ideaApi, type IdeaListItem } from '@/api'

const statusMap: Record<number, string> = { 0: '灵感', 1: '进行中', 2: '已实现', 3: '搁置' }

const loading = ref(false)
const saving = ref(false)
const items = ref<IdeaListItem[]>([])
const totalCount = ref(0)
const pageIndex = ref(1)
const pageSize = ref(20)

const query = ref<{ status?: number; keyword: string; tag: string }>({ keyword: '', tag: '' })

const editorOpen = ref(false)
const editingId = ref<number | null>(null)
const form = ref({ title: '', content: '', tags: '', status: 0 })

onMounted(reload)

async function reload() {
  loading.value = true
  try {
    const page = await ideaApi.list({
      status: query.value.status,
      keyword: query.value.keyword || undefined,
      tag: query.value.tag || undefined,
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

async function openDetail(id: number) {
  const detail = await ideaApi.detail(id)
  openEditFrom(detail)
}

function openEdit(item: IdeaListItem | null) {
  if (item) {
    editingId.value = item.id
    void ideaApi.detail(item.id).then(openEditFrom)
  } else {
    editingId.value = null
    form.value = { title: '', content: '', tags: '', status: 0 }
    editorOpen.value = true
  }
}

function openEditFrom(detail: { id: number; title: string; content: string; tags?: string; status: number }) {
  editingId.value = detail.id
  form.value = {
    title: detail.title,
    content: detail.content,
    tags: detail.tags ?? '',
    status: detail.status
  }
  editorOpen.value = true
}

function closeEditor() {
  editorOpen.value = false
}

async function onSave() {
  if (!form.value.title.trim()) {
    message.warning('标题不能为空')
    return
  }
  saving.value = true
  try {
    if (editingId.value) {
      await ideaApi.update(editingId.value, { ...form.value })
      message.success('点子已更新')
    } else {
      await ideaApi.create({ ...form.value })
      message.success('点子已记录')
    }
    editorOpen.value = false
    await reload()
  } finally {
    saving.value = false
  }
}

async function onDelete(id: number) {
  await ideaApi.remove(id)
  message.success('点子已删除')
  await reload()
}

function tagList(tags?: string) {
  return (tags ?? '').split(',').map(t => t.trim()).filter(Boolean)
}

function statusColor(status: number) {
  return ({ 0: 'blue', 1: 'orange', 2: 'green', 3: 'default' } as Record<number, string>)[status] ?? 'default'
}

function formatTime(time: string) {
  return dayjs(time).format('YYYY-MM-DD HH:mm')
}
</script>

<style scoped>
.idea-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  width: 100%;
}
.idea-main {
  flex: 1;
  min-width: 0;
}
.idea-title {
  display: flex;
  align-items: center;
  gap: 8px;
}
.title-text {
  font-weight: 500;
  cursor: pointer;
}
.title-text:hover {
  color: #1677ff;
}
.idea-meta {
  margin-top: 4px;
  display: flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
}
.tag {
  font-size: 12px;
}
.time {
  color: #999;
  font-size: 12px;
}
.idea-actions {
  display: flex;
  gap: 12px;
  white-space: nowrap;
}
</style>
