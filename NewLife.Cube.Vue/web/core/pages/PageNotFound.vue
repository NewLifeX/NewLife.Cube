<script setup lang="ts">
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRoute, useRouter } from 'vue-router';
import { Back, Search } from '@element-plus/icons-vue';
import StateCard from './components/StateCard.vue';
import { readHistoryBack, readTraceCode } from './statePage.logic';
import { installStatusMessages } from './statusPage.messages';

defineOptions({ name: 'PageNotFound' });

installStatusMessages();

const { t } = useI18n();
const route = useRoute();
const router = useRouter();

/** 真实错误编号：路由 query 带 traceId / errorCode 时才展示 */
const errorCode = computed(() => readTraceCode(route.query as Record<string, unknown>));

function goHome(): void {
  void router.push('/');
}

/** 返回上一页；没有站内历史记录（如直接打开链接）时回工作台 */
function goBack(): void {
  if (typeof window !== 'undefined' && readHistoryBack(window.history.state)) {
    router.back();
    return;
  }
  void router.push('/');
}
</script>

<template>
  <StateCard
    code="404"
    :kicker="t('statusPage.notFound.kicker')"
    :title="t('statusPage.notFound.title')"
    :description="t('statusPage.notFound.desc')"
    :icon="Search"
    tone="primary"
    :error-code="errorCode"
  >
    <template #actions>
      <el-button type="primary" size="large" class="home-link" data-cy="not-found-home" @click="goHome">
        {{ t('statusPage.backWorkbench') }}
      </el-button>
      <el-button size="large" :icon="Back" data-cy="not-found-back" @click="goBack">
        {{ t('statusPage.backPrevious') }}
      </el-button>
    </template>
  </StateCard>
</template>
