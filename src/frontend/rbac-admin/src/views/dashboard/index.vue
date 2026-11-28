<template>
  <a-card title="欢迎使用 PyraminxCube 管理端">
    <a-space direction="vertical" size="large">
      <a-typography-paragraph>
        搭积木式的 .NET 组件包集合 · RBAC 是第一块业务积木。
      </a-typography-paragraph>
      <a-space wrap>
        <a-button type="primary" @click="$router.push('/system/features')">菜单管理</a-button>
        <a-button @click="$router.push('/system/users')">用户管理</a-button>
        <a-button @click="$router.push('/system/roles')">角色管理</a-button>
        <a-button @click="$router.push('/system/audit-logs')">操作日志</a-button>
      </a-space>
    </a-space>
  </a-card>
</template>

<script setup lang="ts">
</script>
