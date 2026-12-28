import type { Component } from 'vue';
import { Box, Cpu, Document, Picture, VideoPlay } from '@element-plus/icons-vue';
import type { FileKindKey } from './fileManager.logic';

export interface FileKindMeta {
  kind: FileKindKey;
  icon: Component;
  color: string;
}

/** 文件类型统一使用 Element Plus 图标和主题令牌，类型筛选与表格图标共用一份元数据 */
const KIND_META: Record<FileKindKey, Omit<FileKindMeta, 'kind'>> = {
  image: { icon: Picture, color: 'var(--el-color-success)' },
  archive: { icon: Box, color: 'var(--el-color-warning)' },
  document: { icon: Document, color: 'var(--el-color-primary)' },
  media: { icon: VideoPlay, color: 'var(--el-color-info)' },
  code: {
    icon: Cpu,
    color: 'color-mix(in srgb, var(--el-color-primary) 72%, var(--el-color-info))',
  },
  other: { icon: Document, color: 'var(--el-text-color-secondary)' },
};

export function fileKindMeta(kind: FileKindKey): FileKindMeta {
  return { kind, ...KIND_META[kind] };
}
