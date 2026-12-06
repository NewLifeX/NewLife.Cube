<script setup lang="ts">
/**
 * 访问规则是系统管理里的普通列表，不进设置中心。
 * 设置中心没有这一项时再套 SettingsPage 会显示「不可用」。
 */
import IndexPage from '@newlifex/cube-vue/core/views/index.vue';
</script>

<template>
  <IndexPage />
</template>
