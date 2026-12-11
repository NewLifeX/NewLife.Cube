<!--
  服务器信息。元数据表达不了会话、缓存、进程模块和程序集，因此整页自定义。
  重启和释放内存已取消，这里不再提供入口。
-->
<template>
  <div v-loading="loading" class="server-page">
    <div class="page-header">
      <h1>{{ t('serverInfo.title') }}</h1>
      <el-button @click="load">{{ t('serverInfo.retry') }}</el-button>
    </div>

    <el-alert v-if="denied" :title="t('serverInfo.noPermission')" type="warning" show-icon :closable="false" />
    <el-alert v-else-if="error" :title="error" type="error" show-icon :closable="false" />

    <template v-else-if="model">
      <CardRow v-if="model.visual?.cards.length" api="Admin/Index" :items="model.visual.cards" />
      <ChartBoard v-if="model.visual?.charts.length" api="Admin/Index" :items="model.visual.charts" />

      <el-card>
        <template #header>{{ t('serverInfo.system') }}</template>
        <el-empty v-if="!systemRows.length" :description="t('serverInfo.empty')" />
        <el-descriptions v-else :column="2" border>
          <el-descriptions-item v-for="row in systemRows" :key="row.name" :label="row.name">
            {{ row.value || '-' }}
          </el-descriptions-item>
        </el-descriptions>
      </el-card>

      <el-card>
        <template #header>{{ t('serverInfo.variables') }}</template>
        <el-empty v-if="!model.headers.length && !model.requestInfo.length" :description="t('serverInfo.empty')" />
        <el-table v-else :data="[...model.headers, ...model.requestInfo]" size="small">
          <el-table-column prop="name" :label="t('adminHome.headerName')" />
          <el-table-column prop="value" :label="t('adminHome.value')" show-overflow-tooltip />
        </el-table>
      </el-card>

      <el-card>
        <template #header>{{ t('serverInfo.session') }}</template>
        <el-empty v-if="!model.sessions.length" :description="t('serverInfo.empty')" />
        <el-table v-else :data="model.sessions" size="small">
          <el-table-column prop="name" :label="t('adminHome.headerName')" />
          <el-table-column prop="value" :label="t('adminHome.value')" show-overflow-tooltip />
        </el-table>
      </el-card>

      <el-card>
        <template #header>{{ t('serverInfo.cache') }}</template>
        <p>{{ t('serverInfo.cacheCount', { count: model.cacheCount }) }}</p>
      </el-card>

      <el-card>
        <template #header>{{ t('serverInfo.modules') }}</template>
        <el-empty v-if="!model.modules.length" :description="t('serverInfo.empty')" />
        <el-table v-else :data="model.modules" size="small">
          <el-table-column prop="name" :label="t('adminHome.fileName')" />
          <el-table-column prop="fileName" :label="t('adminHome.fullPath')" show-overflow-tooltip />
        </el-table>
      </el-card>

      <el-card>
        <template #header>{{ t('serverInfo.assemblies') }}</template>
        <el-empty v-if="!model.assemblies.length" :description="t('serverInfo.empty')" />
        <el-table v-else :data="model.assemblies" size="small">
          <el-table-column prop="name" :label="t('adminHome.fileName')" />
          <el-table-column prop="version" :label="t('adminHome.version')" />
        </el-table>
      </el-card>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { loadServerPage, readHttpStatus, type ServerPageModel } from './serverInfo.logic';
import CardRow from '@newlifex/cube-vue/core/views/components/CardRow.vue';
import ChartBoard from '@newlifex/cube-vue/core/views/components/ChartBoard.vue';

const { t } = useI18n();
const loading = ref(false);
const error = ref('');
const denied = ref(false);
const model = ref<ServerPageModel | null>(null);

const systemRows = computed(() =>
  Object.entries(model.value?.system ?? {}).map(([name, value]) => ({ name, value })),
);

async function load(): Promise<void> {
  loading.value = true;
  error.value = '';
  denied.value = false;
  try {
    model.value = await loadServerPage();
  } catch (err) {
    model.value = null;
    if (readHttpStatus(err) === 403) denied.value = true;
    else error.value = t('serverInfo.loadFailed');
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void load();
});
</script>

<style scoped>
.server-page {
  display: flex;
  flex-direction: column;
  gap: 16px;
  padding: 16px;
}

.page-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.page-header h1 {
  margin: 0;
  font-size: 22px;
  color: var(--el-text-color-primary);
}
</style>
