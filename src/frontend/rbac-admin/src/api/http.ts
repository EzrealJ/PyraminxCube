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

// 响应拦截：统一解包 + 401 处理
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
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('access_token')
      localStorage.removeItem('refresh_token')
      if (router.currentRoute.value.path !== '/login') {
        message.warning('登录已过期，请重新登录')
        void router.push('/login')
      }
    } else {
      const msg = error.response?.data?.message ?? error.message ?? '网络异常'
      message.error(msg)
    }
    return Promise.reject(error)
  }
)

export default http
