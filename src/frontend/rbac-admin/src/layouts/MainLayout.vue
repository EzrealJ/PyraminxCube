<template>
  <a-layout class="layout">
    <a-layout-sider v-model:collapsed="collapsed" collapsible theme="dark">
      <div class="logo">{{ collapsed ? 'PC' : 'PyraminxCube' }}</div>
      <a-menu v-model:selected-keys="selectedKeys" theme="dark" mode="inline" @click="onMenuClick">
        <a-menu-item key="/dashboard">
          <span>首页</span>
        </a-menu-item>
        <template v-for="item in menuTree" :key="item.path ?? item.featureCode">
          <a-sub-menu v-if="item.children?.length" :key="item.featureCode">
            <template #title>
              <span>{{ item.featureName }}</span>
            </template>
            <a-menu-item v-for="child in item.children" :key="child.path ?? child.featureCode">
              <span>{{ child.featureName }}</span>
            </a-menu-item>
          </a-sub-menu>
          <a-menu-item v-else-if="item.path" :key="item.path">
            <span>{{ item.featureName }}</span>
          </a-menu-item>
        </template>
      </a-menu>
    </a-layout-sider>

    <a-layout>
      <a-layout-header class="header">
        <div class="header-title">{{ pageTitle }}</div>
        <div class="header-user">
          <span class="username">{{ username }}</span>
          <a-button type="link" size="small" @click="logout">退出</a-button>
        </div>
      </a-layout-header>
      <a-layout-content class="content">
        <router-view />
      </a-layout-content>
    </a-layout>
  </a-layout>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { featureApi, type FeatureNode } from '@/api'

const route = useRoute()
const router = useRouter()

const collapsed = ref(false)
const selectedKeys = ref<string[]>([route.path])
const menuTree = ref<MenuNode[]>([])
const username = ref(localStorage.getItem('username') ?? '未登录')

const pageTitle = computed(() => (route.meta.title as string) ?? '首页')

onMounted(async () => {
  try {
    // 拉取用户菜单树（后端已按启用 + 非隐藏过滤，并按权限过滤）
    const tree = await featureApi.enabledTree()
    // 仅渲染有前端路由路径的节点（页面/模块），按钮类型不上侧栏
    menuTree.value = filterMenuTree(tree)
  } catch {
    // 菜单加载失败不阻塞页面（路由守卫已保证登录态）
  }
})

interface MenuNode {
  featureCode: string
  featureName: string
  path?: string | null
  children: MenuNode[]
}

function filterMenuTree(nodes: FeatureNode[]): MenuNode[] {
  const result: MenuNode[] = []
  for (const node of nodes) {
    const children = filterMenuTree(node.children ?? [])
    if (node.path || children.length > 0) {
      result.push({
        featureCode: node.featureCode,
        featureName: node.featureName,
        path: node.path,
        children
      })
    }
  }
  return result
}

function onMenuClick({ key }: { key: string }) {
  if (key.startsWith('/')) {
    void router.push(key)
  }
}

function logout() {
  localStorage.removeItem('access_token')
  localStorage.removeItem('refresh_token')
  localStorage.removeItem('username')
  void router.push('/login')
}
</script>

<style scoped>
.layout {
  min-height: 100vh;
}
.logo {
  height: 48px;
  margin: 8px;
  color: #fff;
  font-size: 18px;
  font-weight: 600;
  display: flex;
  align-items: center;
  justify-content: center;
}
.header {
  background: #fff;
  padding: 0 24px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  box-shadow: 0 1px 4px rgba(0, 21, 41, 0.08);
}
.header-title {
  font-size: 16px;
  font-weight: 500;
}
.header-user {
  display: flex;
  align-items: center;
  gap: 8px;
}
.content {
  margin: 16px;
}
</style>
