<template>
  <div>
    <div class="page-header">
      <h1>{{ t('notificationSend.title') }}</h1>
      <p>{{ t('notificationSend.subtitle') }}</p>
    </div>

    <el-card>
      <el-form :model="form" label-width="120px" class="send-form" data-cy="notification-send-form">
        <el-form-item :label="t('notificationSend.subject')" required>
          <el-input v-model="form.title" maxlength="100" show-word-limit />
        </el-form-item>
        <el-form-item :label="t('notificationSend.content')" required>
          <el-input v-model="form.content" type="textarea" :rows="5" maxlength="2000" show-word-limit />
        </el-form-item>
        <el-form-item :label="t('notify.category')">
          <el-select v-model="form.category">
            <el-option v-for="item in categories" :key="item" :label="t(`notify.category${item}`)" :value="item" />
          </el-select>
        </el-form-item>
        <el-form-item :label="t('notificationSend.level')">
          <el-select v-model="form.level">
            <el-option label="Info" value="Info" />
            <el-option label="Warning" value="Warning" />
            <el-option label="Error" value="Error" />
            <el-option label="Urgent" value="Urgent" />
          </el-select>
        </el-form-item>
        <el-form-item :label="t('notificationSend.userId')">
          <UserSearchSelect v-model="form.userId" />
        </el-form-item>
        <el-form-item :label="t('notificationSend.channels')">
          <el-checkbox-group v-model="form.channels">
            <el-checkbox value="InApp">InApp</el-checkbox>
            <el-checkbox value="Mail">Mail</el-checkbox>
            <el-checkbox value="Sms">Sms</el-checkbox>
            <el-checkbox value="AppPush">AppPush</el-checkbox>
          </el-checkbox-group>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="sending" data-cy="notification-send-submit" @click="handleSend">
            {{ t('notificationSend.send') }}
          </el-button>
        </el-form-item>
      </el-form>

      <el-alert v-if="result" :title="result" :type="resultType" :closable="false" show-icon />
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { reactive, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { request } from '@newlifex/cube-vue/core/utils/request';
import UserSearchSelect from '@newlifex/cube-vue/core/components/UserSearchSelect.vue';

const { t } = useI18n();
const categories = ['System', 'Business', 'Security', 'Task', 'Marketing'];
const sending = ref(false);
const result = ref('');
const resultType = ref<'success' | 'error'>('success');

const form = reactive({
  title: '',
  content: '',
  category: 'System',
  level: 'Info',
  userId: 0,
  channels: ['InApp'] as string[],
});

/** 发送通知：标题/内容必填，至少选择一个渠道 */
async function handleSend(): Promise<void> {
  if (!form.title.trim() || !form.content.trim() || form.channels.length === 0) {
    ElMessage.warning(t('notificationSend.required'));
    return;
  }
  sending.value = true;
  result.value = '';
  try {
    const res = (await request.post('/Admin/NotificationSend/Send', {
      title: form.title.trim(),
      content: form.content.trim(),
      category: form.category,
      level: form.level,
      userId: form.userId > 0 ? form.userId : undefined,
      channels: form.channels,
      bizId: `e2e-${Date.now()}`,
    })) as { code?: number; message?: string; data?: unknown };
    if (res?.code === 0) {
      resultType.value = 'success';
      result.value = t('notificationSend.success');
      ElMessage.success(result.value);
    } else {
      resultType.value = 'error';
      result.value = res?.message || t('notificationSend.failed');
      ElMessage.error(result.value);
    }
  } catch (err) {
    resultType.value = 'error';
    result.value = err instanceof Error ? err.message : t('notificationSend.failed');
    ElMessage.error(result.value);
  } finally {
    sending.value = false;
  }
}
</script>

<style scoped>
.page-header {
  margin-bottom: 20px;
}

.page-header h1 {
  margin: 0 0 8px;
  font-size: 24px;
  font-weight: 500;
  color: var(--el-text-color-primary);
}

.page-header p {
  margin: 0;
  font-size: 14px;
  color: var(--el-text-color-secondary);
}

.send-form {
  max-width: 760px;
}
</style>
