<template>
  <div class="lov-cross-page-demo">
    <el-card shadow="never">
      <template #header>Lov 跨页选择测试业务</template>
      <el-alert
        title="刷新页面后，已选值应立即显示名称。打开弹窗后在第 1、2 页勾选，再取消第 1 页的一项，其他页的选择应保留。"
        type="info"
        :closable="false"
        show-icon
      />
      <el-form :model="form" label-width="120px" class="lov-cross-page-form">
        <el-form-item label="测试业务角色">
          <LovSelect
            v-model="form.recordIds"
            :code="demoLovCode"
            multiple
            :page-size="10"
            :fetch-meta="fetchDemoMeta"
            :fetch-list-data="fetchDemoListData"
          />
        </el-form-item>
      </el-form>
      <el-descriptions :column="1" border>
        <el-descriptions-item label="当前提交值">{{ form.recordIds.join(', ') || '未选择' }}</el-descriptions-item>
        <el-descriptions-item label="已选数量">{{ form.recordIds.length }}</el-descriptions-item>
      </el-descriptions>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { reactive } from 'vue';
import LovSelect from '@newlifex/cube-vue/core/components/LovSelect/index.vue';
import { demoLovCode, fetchDemoListData, fetchDemoMeta } from './lovCrossPage.logic';

const form = reactive({
  recordIds: ['1001', '1002', '1003', '1004', '1005', '1011', '1012', '1013', '1014', '1015'],
});
</script>

<style scoped>
.lov-cross-page-demo {
  padding: 24px;
}

.lov-cross-page-form {
  max-width: 760px;
  margin: 24px 0;
}
</style>
