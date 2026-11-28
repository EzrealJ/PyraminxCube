import axios from 'axios'
import { message } from 'ant-design-vue'
import router from '@/router'

/** 统一响应格式（后端 Web.Abstractions.ApiResponse） */
export interface ApiResponse<T = unknown> {
  success: boolean
  message: string | null
  data: T
  errorCode: string | null
}

const http = axios.create({
  baseURL: '/api',
  timeout: 15000
})

// 请求拦截：注入 token
http.interceptors.request.use((config) => {
  const token = localStorage.getItem('access_token')
  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }
  return config
})

/** 用 refresh_token 换新 token；失败返回 null（单飞，避免并发刷新） */
let refreshing: Promise<string | null> | null = null
function refreshTokenOnce(): Promise<string | null> {
  refreshing ??= (async () => {
    try {
      // 裸 axios：不带 Authorization，也不走本实例拦截器
      const r = await axios.post<ApiResponse<{ accessToken: string; refreshToken: string }>>(
        '/api/auth/refresh',
        { refreshToken: localStorage.getItem('refresh_token') },
        { timeout: 10000 }
      )
      if (r.data.success) {
        localStorage.setItem('access_token', r.data.data.accessToken)
        localStorage.setItem('refresh_token', r.data.data.refreshToken)
        return r.data.data.accessToken
      }
    } catch {
      // 续期失败走踢出逻辑
    }
    return null
  })().finally(() => {
    refreshing = null
  })
  return refreshing
}

// 响应拦截：统一解包 + 401 静默续期
http.interceptors.response.use(
  (response) => {
    const result = response.data as ApiResponse
    if (result && typeof result.success === 'boolean') {
      if (!result.success) {
        message.error(result.message ?? '操作失败')
        return Promise.reject(new Error(result.message ?? '操作失败'))
      }
      return result.data
    }
    return response.data
  },
  async (error) => {
    const { response, config } = error
    if (response?.status === 401 && config && !config._retried) {
      config._retried = true
      const newToken = await refreshTokenOnce()
      if (newToken) {
        config.headers.Authorization = `Bearer ${newToken}`
        return http(config)
      }
      localStorage.removeItem('access_token')
      localStorage.removeItem('refresh_token')
      if (router.currentRoute.value.path !== '/login') {
        message.warning('登录已过期，请重新登录')
        void router.push('/login')
      }
    } else {
      const msg = response?.data?.message ?? error.message ?? '网络异常'
      message.error(msg)
    }
    return Promise.reject(error)
  }
)

export default http
