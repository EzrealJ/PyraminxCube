import { createRouter, createWebHistory } from 'vue-router'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: '/login',
      name: 'Login',
      component: () => import('@/views/Login.vue'),
      meta: { public: true }
    },
    {
      path: '/oidc/callback',
      name: 'OidcCallback',
      component: () => import('@/views/OidcCallback.vue'),
      meta: { public: true }
    },
    {
      path: '/',
      component: () => import('@/layouts/MainLayout.vue'),
      redirect: '/dashboard',
      children: [
        {
          path: 'dashboard',
          name: 'Dashboard',
          component: () => import('@/views/dashboard/index.vue'),
          meta: { title: '首页' }
        },
        {
          path: 'ideas',
          name: 'Ideas',
          component: () => import('@/views/ideas/index.vue'),
          meta: { title: '点子库' }
        },
        {
          path: 'todos',
          name: 'Todos',
          component: () => import('@/views/todos/index.vue'),
          meta: { title: '待办中心' }
        },
        {
          path: 'system/features',
          name: 'Features',
          component: () => import('@/views/system/features/index.vue'),
          meta: { title: '菜单管理' }
        },
        {
          path: 'system/users',
          name: 'Users',
          component: () => import('@/views/system/users/index.vue'),
          meta: { title: '用户管理' }
        },
        {
          path: 'system/roles',
          name: 'Roles',
          component: () => import('@/views/system/roles/index.vue'),
          meta: { title: '角色管理' }
        },
        {
          path: 'system/role-perms',
          name: 'RolePerms',
          component: () => import('@/views/system/role-perms/index.vue'),
          meta: { title: '角色授权' }
        },
        {
          path: 'system/dimensions',
          name: 'Dimensions',
          component: () => import('@/views/system/dimensions/index.vue'),
          meta: { title: '数据维度' }
        },
        {
          path: 'system/audit-logs',
          name: 'AuditLogs',
          component: () => import('@/views/system/auditlogs/index.vue'),
          meta: { title: '操作日志' }
        }
      ]
    },
    { path: '/:pathMatch(.*)*', redirect: '/' }
  ]
})

// 路由守卫：未登录跳转登录页
router.beforeEach((to) => {
  if (to.meta.public) return true
  if (!localStorage.getItem('access_token')) {
    return { path: '/login', query: { redirect: to.fullPath } }
  }
  return true
})

export default router
