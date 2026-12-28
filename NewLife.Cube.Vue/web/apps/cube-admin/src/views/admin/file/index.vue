<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { FolderAdd, Plus, Refresh } from '@element-plus/icons-vue';
import { fileKindMeta } from './fileKindMeta';
import { useFileManager } from './useFileManager';
import DirectoryTree from './components/DirectoryTree.vue';
import FileTable from './components/FileTable.vue';

defineOptions({ name: 'AdminFileManager' });

const { t } = useI18n();
const uploadRef = ref();
const avatarUploadRef = ref();
const fm = useFileManager({ uploadRef, avatarUploadRef });
const kindInfo = fileKindMeta;

onMounted(() => {
  void fm.load();
});
</script>

<template>
  <div class="file-manager-page">
    <div class="page-header">
      <h1>{{ t('fileManager.title') }}</h1>
      <p>{{ t('fileManager.subtitle') }}</p>
    </div>

    <el-card shadow="never" class="file-card">
      <template #header>
        <div class="card-header">
          <span>{{ t('fileManager.operations') }}</span>
          <div class="card-actions">
            <el-button type="primary" @click="fm.openUploadDialog">
              <el-icon><Plus /></el-icon>
              {{ t('fileManager.uploadFile') }}
            </el-button>
            <el-button @click="fm.handleMkdir" data-cy="file-mkdir">
              <el-icon><FolderAdd /></el-icon>
              {{ t('fileManager.mkdir') }}
            </el-button>
            <el-button
              v-if="fm.clipboardCount > 0"
              type="warning"
              @click="fm.handlePaste"
              data-cy="file-paste"
            >
              {{ fm.moveMode ? t('fileManager.moveHere') : t('fileManager.pasteHere') }}
            </el-button>
            <el-button :loading="fm.loading.list" @click="fm.refresh">
              <el-icon><Refresh /></el-icon>
              {{ t('grid.refresh') }}
            </el-button>
          </div>
        </div>
      </template>

      <div class="file-layout">
        <aside class="file-tree">
          <div class="file-tree-title">{{ t('fileManager.directory') }}</div>
          <DirectoryTree
            :nodes="fm.treeRows"
            :current-key="fm.currentTreeNodeKey"
            @select="fm.selectDirectory"
            @toggle="fm.toggleTreeNode"
          />
        </aside>

        <section class="file-main">
          <div class="file-operations">
            <el-breadcrumb separator="/" class="file-breadcrumb">
              <el-breadcrumb-item v-for="(crumb, index) in fm.breadcrumbs" :key="crumb.path">
                <el-link
                  v-if="index < fm.breadcrumbs.length - 1"
                  type="primary"
                  :underline="false"
                  @click="fm.selectDirectory(crumb.path)"
                >
                  {{ crumb.label }}
                </el-link>
                <span v-else class="file-breadcrumb__current">{{ crumb.label }}</span>
              </el-breadcrumb-item>
            </el-breadcrumb>
            <el-select
              :model-value="fm.sort"
              :placeholder="t('fileManager.sortHint')"
              style="width: 120px"
              @change="fm.changeSort"
            >
              <el-option :label="t('common.name')" value="name" />
              <el-option :label="t('fileManager.size')" value="size" />
              <el-option :label="t('fileManager.time')" value="lastwrite" />
            </el-select>
          </div>

          <div class="file-toolbar">
            <div class="file-filter" role="group" :aria-label="t('fileManager.filterByType')">
              <button
                type="button"
                class="file-chip"
                :class="{ 'is-active': fm.activeKind === 'all' }"
                @click="fm.setKind('all')"
              >
                {{ t('fileManager.kind.all') }}
                <span class="file-chip__count">{{ fm.filters.total }}</span>
              </button>
              <button
                v-for="item in fm.filters.kinds"
                :key="item.kind"
                type="button"
                class="file-chip"
                :class="{ 'is-active': fm.activeKind === item.kind }"
                :style="{ '--chip-color': kindInfo(item.kind).color }"
                @click="fm.setKind(fm.activeKind === item.kind ? 'all' : item.kind)"
              >
                <el-icon><component :is="kindInfo(item.kind).icon" /></el-icon>
                {{ t(`fileManager.kind.${item.kind}`) }}
                <span class="file-chip__count">{{ item.count }}</span>
              </button>
            </div>
            <span class="file-summary">{{
              t('fileManager.currentDirectoryCount', { count: fm.fileList.length })
            }}</span>
          </div>

          <el-alert
            v-if="fm.loadError"
            class="file-alert"
            type="error"
            :title="t('common.loadFailed')"
            :closable="false"
            show-icon
          >
            <el-button link type="primary" @click="fm.refresh">{{ t('grid.retryList') }}</el-button>
          </el-alert>
          <FileTable
            v-else
            :entries="fm.visibleEntries"
            :loading="fm.loading.list"
            :filtered="fm.activeKind !== 'all'"
            @open="fm.openDirectory"
            @go-up="fm.goUp"
            @action="fm.runRowAction"
            @clear-filter="fm.clearFilter"
          />
        </section>
      </div>
    </el-card>

    <!-- 上传对话框 -->
    <el-dialog v-model="fm.showUploadDialog" :title="t('fileManager.uploadFile')" width="500px">
      <el-form :model="fm.uploadForm" label-width="80px">
        <el-form-item :label="t('fileManager.uploadPath')">
          <el-input v-model="fm.uploadForm.r" :placeholder="t('fileManager.uploadPathHint')" />
        </el-form-item>
        <el-form-item :label="t('fileManager.selectFile')">
          <el-upload
            ref="uploadRef"
            :http-request="fm.uploadFile"
            :data="fm.uploadForm"
            :auto-upload="false"
            :show-file-list="true"
            :limit="1"
            @change="fm.onUploadChange"
            @success="fm.onUploadSuccess"
            @error="fm.onUploadError"
          >
            <el-button type="primary">{{ t('fileManager.selectFile') }}</el-button>
          </el-upload>
        </el-form-item>
      </el-form>

      <template #footer>
        <el-button @click="fm.showUploadDialog = false">{{ t('button.cancel') }}</el-button>
        <el-button
          type="primary"
          :loading="fm.loading.upload"
          :disabled="fm.selectedUploadCount === 0"
          @click="fm.handleUpload"
        >
          {{ t('fileManager.upload') }}
        </el-button>
      </template>
    </el-dialog>

    <!-- 头像上传对话框 -->
    <el-dialog v-model="fm.showAvatarDialog" :title="t('fileManager.uploadAvatar')" width="400px">
      <el-upload
        ref="avatarUploadRef"
        :http-request="fm.uploadAvatarFile"
        :auto-upload="false"
        :show-file-list="true"
        :limit="1"
        accept="image/*"
      >
        <el-button type="primary">{{ t('fileManager.selectAvatar') }}</el-button>
        <template #tip>
          <div class="el-upload__tip">
            {{ t('fileManager.avatarTip') }}
          </div>
        </template>
      </el-upload>

      <template #footer>
        <el-button @click="fm.showAvatarDialog = false">{{ t('button.cancel') }}</el-button>
        <el-button type="primary" :loading="fm.loading.avatar" @click="fm.handleAvatarUpload">
          {{ t('fileManager.upload') }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<style scoped>
.file-manager-page {
  min-width: 0;
}

.page-header {
  margin-bottom: 20px;
}

.page-header h1 {
  margin: 0 0 8px;
  font-size: 24px;
  font-weight: 500;
}

.page-header p {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 14px;
}

.card-header {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 10px 16px;
}

.card-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.card-actions .el-button + .el-button {
  margin-left: 0;
}

.file-layout {
  display: grid;
  grid-template-columns: 240px minmax(0, 1fr);
  gap: 20px;
  align-items: start;
}

.file-tree {
  min-width: 0;
  max-height: calc(100vh - 360px);
  overflow: auto;
  padding: 2px 12px 8px 0;
  border-right: 1px solid var(--el-border-color-lighter);
}

.file-tree-title {
  margin: 0 0 6px;
  padding-inline-start: 8px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  font-weight: 500;
}

.file-main {
  min-width: 0;
}

.file-operations {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px 16px;
  margin-bottom: 14px;
}

.file-breadcrumb {
  flex: 1 1 auto;
  min-width: 0;
}

.file-breadcrumb__current {
  color: var(--el-text-color-primary);
  font-weight: 500;
}

.file-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px 16px;
}

.file-filter {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.file-chip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 2px 10px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: transparent;
  color: var(--chip-color, var(--el-text-color-regular));
  font: inherit;
  font-size: 12px;
  line-height: 20px;
  cursor: pointer;
  transition:
    background-color 0.15s,
    border-color 0.15s;
}

.file-chip:hover {
  border-color: var(--chip-color, var(--el-color-primary));
  background: color-mix(in srgb, var(--chip-color, var(--el-color-primary)) 8%, transparent);
}

.file-chip.is-active {
  border-color: var(--chip-color, var(--el-color-primary));
  background: color-mix(in srgb, var(--chip-color, var(--el-color-primary)) 14%, transparent);
  font-weight: 500;
}

.file-chip:focus-visible {
  outline: 2px solid var(--el-color-primary-light-5);
  outline-offset: 2px;
}

.file-chip__count {
  color: var(--el-text-color-secondary);
  font-variant-numeric: tabular-nums;
}

.file-summary {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.file-alert {
  margin-top: 10px;
}

@media (max-width: 960px) {
  .file-layout {
    grid-template-columns: 208px minmax(0, 1fr);
    gap: 16px;
  }
}

@media (max-width: 760px) {
  .file-layout {
    grid-template-columns: minmax(0, 1fr);
  }

  .file-tree {
    max-height: 220px;
    padding: 0 0 8px;
    border-right: none;
    border-bottom: 1px solid var(--el-border-color-lighter);
  }
}
</style>
