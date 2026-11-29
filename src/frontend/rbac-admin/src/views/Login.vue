<template>
  <div class="login-page">
    <a-card class="login-card" title="PyraminxCube 管理端">
      <a-form :model="form" layout="vertical" @finish="onLogin">
        <a-form-item label="用户名" name="username" :rules="[{ required: true, message: '请输入用户名' }]">
          <a-input v-model:value="form.username" placeholder="admin" size="large" />
        </a-form-item>
        <a-form-item label="密码" name="password" :rules="[{ required: true, message: '请输入密码' }]">
          <a-input-password v-model:value="form.password" placeholder="密码" size="large" />
        </a-form-item>
        <a-button type="primary" html-type="submit" size="large" block :loading="loading">
          登录
        </a-button>
      </a-form>

      <template v-if="oidc">
        <a-divider plain>或</a-divider>
        <a-button size="large" block @click="startOidc">
          使用 {{ oidc.displayName }} 登录
        </a-button>
      </template>
    </a-card>
  </div>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { message } from 'ant-design-vue'
import { authApi } from '@/api'

const route = useRoute()
const router = useRouter()

const form = reactive({ username: '', password: '' })
const loading = ref(false)
const oidc = ref<{ displayName: string } | null>(null)

onMounted(async () => {
  try {
    // 未启用时后端 404，静默隐藏按钮
    oidc.value = await authApi.oidcStatus()
  } catch {
    oidc.value = null
  }
})

function startOidc() {
  const redirect = (route.query.redirect as string) ?? '/'
  window.location.href = `/api/auth/oidc/challenge?redirect=${encodeURIComponent(redirect)}`
}

async function onLogin() {
  loading.value = true
  try {
    const result = await authApi.login({ username: form.username, password: form.password })
    localStorage.setItem('access_token', result.accessToken)
    localStorage.setItem('refresh_token', result.refreshToken)
    localStorage.setItem('username', result.username)

    // OIDC 联合模式(登录页带 oidc=1):先与本 IdP 建立会话,再跳回 /connect/authorize 完成第三方授权
    if (route.query.oidc === '1' && route.query.returnUrl) {
      await fetch('/api/oidc/session', {
        method: 'POST',
        headers: { Authorization: `Bearer ${result.accessToken}` }
      })
      window.location.href = route.query.returnUrl as string
      return
    }

    message.success('登录成功')
    void router.push((route.query.redirect as string) ?? '/')
  } finally {
    loading.value = false
  }
}
</script>

<style scoped>
.login-page {
  min-height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  background: linear-gradient(135deg, #1677ff 0%, #001529 100%);
}
.login-card {
  width: 400px;
  box-shadow: 0 8px 40px rgba(0, 0, 0, 0.3);
}
</style>
