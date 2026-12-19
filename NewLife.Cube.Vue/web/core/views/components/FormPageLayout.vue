<template>
  <div class="form-page-layout">
    <div class="fpl-scroll">
      <slot name="header" />
      <slot />
    </div>
    <div class="fpl-actions">
      <slot name="actions" />
    </div>
  </div>
</template>

<style lang="scss" scoped>
/*
 * 独立路由表单页（form.vue / object.vue）的统一骨架：
 * 页头 + 表单卡片在中间滚动，底部操作条固定在可视区底部（内容不足一屏时沉底）。
 */
.form-page-layout {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  gap: 16px;
  width: 100%;
  max-width: 1120px;
  min-height: 0;
  margin: 0 auto;
  box-sizing: border-box;
}

.fpl-scroll {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  gap: 16px;
  min-height: 0;
  padding-bottom: 4px;
  overflow-y: auto;
}

.fpl-actions {
  position: sticky;
  bottom: 0;
  z-index: 2;
  flex: none;
}

@media (max-width: 760px) {
  .form-page-layout {
    gap: 12px;
  }

  .fpl-scroll {
    gap: 12px;
  }
}
</style>
