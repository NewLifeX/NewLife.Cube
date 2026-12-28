import { computed, reactive, ref, type Ref } from 'vue';
import { ElMessage, ElMessageBox, type UploadRequestOptions } from 'element-plus';
import { useI18n } from 'vue-i18n';
import { client, request } from '@newlifex/cube-vue/core/utils/request';
import {
  ROOT_TREE_KEY,
  applyDirectoryEntries,
  buildBreadcrumbs,
  countFileKinds,
  createDirectoryTree,
  createParentEntry,
  directoryTrail,
  filterFileEntries,
  flattenDirectoryTree,
  kindOf,
  normalizeDirectoryPath,
  normalizeFileEntries,
  parentDirectoryPath,
  setTreeNodeLoading,
  treeKeyOf,
} from './fileManager.logic';
import type {
  DirectoryTreeState,
  FileEntry,
  FileKindFilterValue,
  FileRowAction,
  FileSort,
} from './fileManager.logic';

export interface FileManagerOptions {
  uploadRef?: Ref<unknown>;
  avatarUploadRef?: Ref<unknown>;
}

/**
 * 文件管理页的状态与动作。
 *
 * 目录列表与右侧文件列表共用一次 `/Admin/File` 响应；目录树按展开层级按需取数，
 * 不再在进入页面或点击目录时重复请求整棵树。
 */
export function useFileManager(options: FileManagerOptions = {}) {
  const { t } = useI18n();

  const currentPath = ref('');
  const sort = ref<FileSort>('name');
  const activeKind = ref<FileKindFilterValue>('all');
  const fileList = ref<FileEntry[]>([]);
  const loadError = ref(false);
  const treeState = ref<DirectoryTreeState>(createDirectoryTree());
  const expandedKeys = reactive(new Set<string>([ROOT_TREE_KEY]));

  const clipboardCount = ref(0);
  const moveMode = ref(false);

  const loading = reactive({
    list: false,
    upload: false,
    avatar: false,
  });

  const showUploadDialog = ref(false);
  const showAvatarDialog = ref(false);
  const uploadForm = reactive({ r: '' });
  const selectedUploadCount = ref(0);

  let listRequestId = 0;

  const breadcrumbs = computed(() =>
    buildBreadcrumbs(currentPath.value, t('fileManager.directory')),
  );
  const currentTreeNodeKey = computed(() => treeKeyOf(currentPath.value));
  const treeRows = computed(() => flattenDirectoryTree(treeState.value, expandedKeys));
  const filters = computed(() => countFileKinds(fileList.value));

  /** 表格首行插入独立的“返回上级”，不再把后端的 ../ 当普通目录展示 */
  const visibleEntries = computed<FileEntry[]>(() => {
    const rows = filterFileEntries(fileList.value, activeKind.value);
    const parent = createParentEntry(currentPath.value);
    return parent ? [parent, ...rows] : rows;
  });

  async function fetchEntries(path: string, order: FileSort): Promise<FileEntry[]> {
    const response = await request.get('/Admin/File', {
      params: { r: path || undefined, sort: order },
    });
    return normalizeFileEntries(response);
  }

  /** 加载右侧列表；同一次响应同时刷新目录树中该节点的子目录 */
  async function loadList(path = currentPath.value, order = sort.value) {
    const normalized = normalizeDirectoryPath(path);
    const requestId = ++listRequestId;
    loading.list = true;
    loadError.value = false;
    treeState.value = setTreeNodeLoading(treeState.value, normalized, true);

    try {
      const entries = await fetchEntries(normalized, order);
      treeState.value = applyDirectoryEntries(treeState.value, normalized, entries);
      if (requestId !== listRequestId) return;

      fileList.value = entries;
      if (
        activeKind.value !== 'all' &&
        !entries.some((entry) => !entry.isDirectory && kindOf(entry.name) === activeKind.value)
      ) {
        activeKind.value = 'all';
      }
    } catch {
      treeState.value = setTreeNodeLoading(treeState.value, normalized, false);
      if (requestId !== listRequestId) return;

      fileList.value = [];
      loadError.value = true;
    } finally {
      if (requestId === listRequestId) loading.list = false;
    }
  }

  async function load() {
    currentPath.value = '';
    expandedKeys.add(ROOT_TREE_KEY);
    await loadList('', sort.value);
  }

  async function refresh() {
    await loadList(currentPath.value, sort.value);
  }

  /** 切换目录只更新当前页的右侧列表和目录树展开态，不做路由跳转，也不重建整棵树 */
  async function selectDirectory(path: string) {
    const normalized = normalizeDirectoryPath(path);
    currentPath.value = normalized;
    activeKind.value = 'all';
    for (const item of directoryTrail(normalized)) expandedKeys.add(treeKeyOf(item));
    await loadList(normalized, sort.value);
  }

  /** 展开箭头：已加载的子目录直接展开；首次展开时才请求这一层 */
  async function loadTreeChildren(key: string) {
    const node = treeState.value[key];
    if (!node || node.loaded || node.loading) return;

    treeState.value = setTreeNodeLoading(treeState.value, node.path, true);
    try {
      const entries = await fetchEntries(node.path, 'name');
      treeState.value = applyDirectoryEntries(treeState.value, node.path, entries);
    } catch {
      treeState.value = setTreeNodeLoading(treeState.value, node.path, false);
    }
  }

  function toggleTreeNode(key: string) {
    if (expandedKeys.has(key)) {
      expandedKeys.delete(key);
      return;
    }
    expandedKeys.add(key);
    void loadTreeChildren(key);
  }

  function changeSort(value: unknown) {
    if (value !== 'name' && value !== 'size' && value !== 'lastwrite') return;
    sort.value = value;
    void loadList(currentPath.value, value);
  }

  function setKind(kind: FileKindFilterValue) {
    activeKind.value = kind;
  }

  function clearFilter() {
    activeKind.value = 'all';
  }

  async function openDirectory(row: FileEntry) {
    if (row.isParent) {
      await goUp();
      return;
    }
    await selectDirectory(row.path);
  }

  async function goUp() {
    if (!currentPath.value) return;
    await selectDirectory(parentDirectoryPath(currentPath.value));
  }

  function openUploadDialog() {
    const upload = options.uploadRef?.value as { clearFiles?: () => void } | undefined;
    upload?.clearFiles?.();
    selectedUploadCount.value = 0;
    uploadForm.r = currentPath.value;
    showUploadDialog.value = true;
  }

  async function downloadFile(row: FileEntry) {
    try {
      // 二进制响应会被 API 拦截器直接还原为 Blob；默认 request 代理还会再取一次 .data，因此下载走原始 client
      const response = await client.post('/Admin/File/Download', null, {
        params: { r: row.path },
        responseType: 'blob',
      });
      const blob =
        response instanceof Blob ? response : (response as unknown as { data?: Blob }).data;
      if (!(blob instanceof Blob)) return;

      const url = window.URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = row.name;
      document.body.appendChild(link);
      link.click();
      document.body.removeChild(link);
      window.URL.revokeObjectURL(url);
    } catch {
      // 错误提示已经在 request 拦截器中自动处理
    }
  }

  async function compressFile(row: FileEntry) {
    try {
      await request.post('/Admin/File/Compress', null, { params: { r: row.path } });
      await refresh();
    } catch {
      // 错误提示已经在 request 拦截器中自动处理
    }
  }

  async function decompressFile(row: FileEntry) {
    try {
      await request.post('/Admin/File/Decompress', null, { params: { r: row.path } });
      await refresh();
    } catch {
      // 错误提示已经在 request 拦截器中自动处理
    }
  }

  async function copyEntry(row: FileEntry, move: boolean) {
    try {
      // FileController 的简单参数从查询串/表单绑定；f 必须是相对路径，子目录中的文件不能只传文件名
      await request.post('/Admin/File/Copy', null, {
        params: { r: currentPath.value || undefined, f: row.path },
      });
      clipboardCount.value = 1;
      moveMode.value = move;
      ElMessage.success(move ? t('fileManager.moveReady') : t('fileManager.copyReady'));
    } catch {
      // 错误提示已经在 request 拦截器中自动处理
    }
  }

  async function renameEntry(row: FileEntry) {
    try {
      const { value } = await ElMessageBox.prompt(
        t('fileManager.renamePrompt'),
        t('fileManager.rename'),
        {
          confirmButtonText: t('button.confirm'),
          cancelButtonText: t('button.cancel'),
          inputValue: row.name,
          inputPattern: /^[^\\/]+$/,
          inputErrorMessage: t('fileManager.invalidName'),
        },
      );
      if (!value || value.trim() === row.name) return;
      await request.post('/Admin/File/Rename', null, {
        params: { r: row.path, name: value.trim() },
      });
      ElMessage.success(t('fileManager.renameSuccess'));
      await refresh();
    } catch {
      // 取消或请求错误：请求层的错误提示已经处理
    }
  }

  async function deleteEntry(row: FileEntry) {
    try {
      await ElMessageBox.confirm(
        t('fileManager.deleteConfirm', { name: row.name }),
        t('fileManager.confirmDelete'),
        {
          confirmButtonText: t('button.confirm'),
          cancelButtonText: t('button.cancel'),
          type: 'warning',
        },
      );
      await request.post('/Admin/File/Delete', null, { params: { r: row.path } });
      await refresh();
    } catch {
      // 取消或请求错误：请求层的错误提示已经处理
    }
  }

  async function runRowAction(action: FileRowAction, row: FileEntry) {
    switch (action) {
      case 'download':
        await downloadFile(row);
        break;
      case 'compress':
        await compressFile(row);
        break;
      case 'decompress':
        await decompressFile(row);
        break;
      case 'copy':
        await copyEntry(row, false);
        break;
      case 'move':
        await copyEntry(row, true);
        break;
      case 'rename':
        await renameEntry(row);
        break;
      case 'delete':
        await deleteEntry(row);
        break;
    }
  }

  async function handleMkdir() {
    try {
      const { value } = await ElMessageBox.prompt(
        t('fileManager.mkdirPrompt'),
        t('fileManager.mkdir'),
        {
          confirmButtonText: t('button.confirm'),
          cancelButtonText: t('button.cancel'),
          inputPattern: /^[^\\/]+$/,
          inputErrorMessage: t('fileManager.invalidName'),
        },
      );
      if (!value?.trim()) return;
      await request.post('/Admin/File/Mkdir', null, {
        params: { r: currentPath.value || undefined, name: value.trim() },
      });
      ElMessage.success(t('fileManager.mkdirSuccess'));
      await refresh();
    } catch {
      // 取消或请求错误：请求层的错误提示已经处理
    }
  }

  function onUploadChange(_file: unknown, files: unknown[]) {
    selectedUploadCount.value = files.length;
  }

  /**
   * 走统一的 request 实例上传：自动携带登录凭据、刷新令牌并复用 baseUrl / CORS 规则；
   * el-upload 直接配置 action 会绕过请求拦截器，跨域时既不带头也不带 Cookie。
   */
  async function uploadFile(options: UploadRequestOptions) {
    const formData = new FormData();
    formData.append('file', options.file);
    try {
      // 上传动作的 r 由查询串绑定（OpenAPI 标注 in=query）；只放表单会被忽略并落到根目录
      await request.post('/Admin/File/Upload', formData, {
        params: { r: uploadForm.r || undefined },
        headers: { 'Content-Type': 'multipart/form-data' },
      });
      options.onSuccess?.({});
    } catch (error: any) {
      options.onError?.(error);
    }
  }

  async function uploadAvatarFile(options: UploadRequestOptions) {
    const formData = new FormData();
    formData.append('file', options.file);
    try {
      await request.post('/Admin/File/UploadAvatar', formData, {
        headers: { 'Content-Type': 'multipart/form-data' },
      });
      options.onSuccess?.({});
    } catch (error: any) {
      options.onError?.(error);
    }
  }

  async function handleUpload() {
    const upload = options.uploadRef?.value as { submit?: () => unknown } | undefined;
    if (!upload?.submit || selectedUploadCount.value === 0 || loading.upload) return;
    try {
      loading.upload = true;
      await upload.submit();
    } catch {
      // 错误提示已经在 request 拦截器中自动处理
      loading.upload = false;
    }
  }

  async function onUploadSuccess() {
    if (!showUploadDialog.value) return;
    const upload = options.uploadRef?.value as { clearFiles?: () => void } | undefined;
    upload?.clearFiles?.();
    selectedUploadCount.value = 0;
    loading.upload = false;
    showUploadDialog.value = false;
    uploadForm.r = currentPath.value;
    await refresh();
  }

  function onUploadError() {
    loading.upload = false;
  }

  async function handleAvatarUpload() {
    const upload = options.avatarUploadRef?.value as { submit?: () => unknown } | undefined;
    if (!upload?.submit) return;
    try {
      loading.avatar = true;
      await upload.submit();
      showAvatarDialog.value = false;
    } catch {
      // 错误提示已经在 request 拦截器中自动处理
    } finally {
      loading.avatar = false;
    }
  }

  async function handlePaste() {
    try {
      await request.post(moveMode.value ? '/Admin/File/Move' : '/Admin/File/Paste', null, {
        params: { r: currentPath.value || undefined },
      });
      clipboardCount.value = 0;
      moveMode.value = false;
      ElMessage.success(t('fileManager.pasteSuccess'));
      await refresh();
    } catch {
      // 错误提示已经在 request 拦截器中自动处理
    }
  }

  return reactive({
    currentPath,
    sort,
    activeKind,
    fileList,
    loadError,
    clipboardCount,
    moveMode,
    loading,
    showUploadDialog,
    showAvatarDialog,
    uploadForm,
    selectedUploadCount,
    breadcrumbs,
    currentTreeNodeKey,
    treeRows,
    filters,
    visibleEntries,
    load,
    refresh,
    selectDirectory,
    toggleTreeNode,
    changeSort,
    setKind,
    clearFilter,
    openDirectory,
    goUp,
    runRowAction,
    openUploadDialog,
    uploadFile,
    uploadAvatarFile,
    handleMkdir,
    handleUpload,
    onUploadChange,
    onUploadSuccess,
    onUploadError,
    handleAvatarUpload,
    handlePaste,
  });
}
