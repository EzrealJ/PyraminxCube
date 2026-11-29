<template>
  <div class="callback-page">
    <a-spin size="large" />
    <p>{{ statusText }}</p>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { message } from 'ant-design-vue'

const router = useRouter()
const statusText = ref('正在完成登录…')

onMounted(() => {
  // OIDC 回调令牌在 fragment（#）中，前端解析后立即入库，避免刷新重放
  const hash = window.location.hash.startsWith('#') ? window.location.hash.slice(1) : ''
  const params = new URLSearchParams(hash)
  const accessToken = params.get('access_token')
  const refreshToken = params.get('refresh_token')
  const username = params.get('username') ?? ''
  const redirect = params.get('redirect') ?? '/'

  if (!accessToken || !refreshToken) {
    statusText.value = '登录失败：未收到有效令牌'
    message.error('登录失败，请重试')
    setTimeout(() => void router.push('/login'), 1500)
    return
  }

  localStorage.setItem('access_token', accessToken)
  localStorage.setItem('refresh_token', refreshToken)
  localStorage.setItem('username', username)
  // 清掉地址栏里的令牌痕迹
  window.history.replaceState(null, '', window.location.pathname + redirect)
  void router.push(redirect)
})
</script>

<style scoped>
.callback-page {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 16px;
  color: #666;
}
</style>
