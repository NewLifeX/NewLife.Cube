<template>
  <div>
    <div class="page-header">
      <h1>{{ t('fileManager.title') }}</h1>
      <p>{{ t('fileManager.subtitle') }}</p>
    </div>

    <el-card>
      <template #header>
        <div class="card-header">
          <span>{{ t('fileManager.operations') }}</span>
          <div>
            <el-button type="primary" @click="showUploadDialog = true">
              <el-icon><Plus /></el-icon>
              {{ t('fileManager.uploadFile') }}
            </el-button>
            <el-button @click="handleMkdir" data-cy="file-mkdir">
              <el-icon><FolderAdd /></el-icon>
              {{ t('fileManager.mkdir') }}
            </el-button>
            <el-button v-if="clipboardCount > 0" type="warning" @click="handlePaste" data-cy="file-paste">
              {{ moveMode ? t('fileManager.moveHere') : t('fileManager.pasteHere') }}
            </el-button>
            <el-button @click="refreshFileList">
              <el-icon><Refresh /></el-icon>
              {{ t('grid.refresh') }}
            </el-button>
          </div>
        </div>
      </template>

      <div class="file-layout">
        <!-- 左侧目录树：与 ACE 一致，方便在层级间快速切换 -->
        <aside class="file-tree" v-loading="loading.tree">
          <div class="file-tree-title">{{ t('fileManager.directory') }}</div>
          <el-tree
            :data="directoryTree"
            node-key="path"
            :props="{ label: 'label', children: 'children' }"
            :default-expanded-keys="['']"
            :current-node-key="currentPath"
            highlight-current
            :expand-on-click-node="false"
            @node-click="onTreeClick"
          />
        </aside>

        <section class="file-main">
          <div class="file-operations">
            <el-breadcrumb separator="/">
              <el-breadcrumb-item v-for="(crumb, index) in breadcrumbs" :key="crumb.path">
                <el-link v-if="index < breadcrumbs.length - 1" type="primary" @click="navigate(crumb.path)">
                  {{ crumb.label }}
                </el-link>
                <span v-else>{{ crumb.label }}</span>
              </el-breadcrumb-item>
            </el-breadcrumb>
            <el-select v-model="queryForm.sort" :placeholder="t('fileManager.sortHint')" style="width: 120px" @change="getFileList">
              <el-option :label="t('common.name')" value="name" />
              <el-option :label="t('fileManager.size')" value="size" />
              <el-option :label="t('fileManager.time')" value="time" />
            </el-select>
          </div>

          <div class="file-list" v-loading="loading.list">
            <el-table :data="fileList" style="width: 100%">
              <el-table-column :label="t('fileManager.fileName')" min-width="240">
                <template #default="{ row }">
                  <el-button v-if="row.directory" link type="primary" @click="enterDirectory(row as FileInfo)">
                    📁 {{ row.name }}
                  </el-button>
                  <span v-else>{{ iconOf(row as FileInfo) }} {{ row.name }}</span>
                </template>
              </el-table-column>
              <el-table-column prop="size" :label="t('fileManager.size')" width="110" />
              <el-table-column prop="modified" :label="t('fileManager.modified')" width="180" />
              <el-table-column prop="type" :label="t('fileManager.type')" width="100" />
              <el-table-column :label="t('common.actions')" width="520">
                <template #default="{ row }">
                  <!-- 只有文件能下载、压缩、解压，且解压只对压缩包开放 -->
                  <el-button v-if="!row.directory" size="small" @click="handleDownload(row as FileInfo)">
                    {{ t('fileManager.download') }}
                  </el-button>
                  <el-button v-if="canCompress(row as FileInfo)" size="small" @click="handleCompress(row as FileInfo)">
                    {{ t('fileManager.compress') }}
                  </el-button>
                  <el-button v-if="canDecompress(row as FileInfo)" size="small" @click="handleDecompress(row as FileInfo)">
                    {{ t('fileManager.decompress') }}
                  </el-button>
                  <el-button size="small" @click="handleCopy(row as FileInfo, false)">
                    {{ t('fileManager.copy') }}
                  </el-button>
                  <el-button size="small" @click="handleCopy(row as FileInfo, true)">
                    {{ t('fileManager.move') }}
                  </el-button>
                  <el-button size="small" @click="handleRename(row as FileInfo)">
                    {{ t('fileManager.rename') }}
                  </el-button>
                  <el-button size="small" type="danger" @click="handleDelete(row as FileInfo)">
                    {{ t('button.delete') }}
                  </el-button>
                </template>
              </el-table-column>
            </el-table>
          </div>
        </section>
      </div>
    </el-card>

    <!-- 上传对话框 -->
    <el-dialog v-model="showUploadDialog" :title="t('fileManager.uploadFile')" width="500px">
      <el-form :model="uploadForm" label-width="80px">
        <el-form-item :label="t('fileManager.uploadPath')">
          <el-input v-model="uploadForm.r" :placeholder="t('fileManager.uploadPathHint')" />
        </el-form-item>
        <el-form-item :label="t('fileManager.selectFile')">
          <el-upload
            ref="uploadRef"
            :action="uploadAction"
            :data="uploadForm"
            :auto-upload="false"
            :show-file-list="true"
            :limit="1"
          >
            <el-button type="primary">{{ t('fileManager.selectFile') }}</el-button>
          </el-upload>
        </el-form-item>
      </el-form>

      <template #footer>
        <el-button @click="showUploadDialog = false">{{ t('button.cancel') }}</el-button>
        <el-button type="primary" :loading="loading.upload" @click="handleUpload">
          {{ t('fileManager.upload') }}
        </el-button>
      </template>
    </el-dialog>

    <!-- 头像上传对话框 -->
    <el-dialog v-model="showAvatarDialog" :title="t('fileManager.uploadAvatar')" width="400px">
      <el-upload
        ref="avatarUploadRef"
        :action="uploadAvatarAction"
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
        <el-button @click="showAvatarDialog = false">{{ t('button.cancel') }}</el-button>
        <el-button type="primary" :loading="loading.avatar" @click="handleAvatarUpload">
          {{ t('fileManager.upload') }}
        </el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { ElMessageBox } from 'element-plus'
import { ElMessage } from 'element-plus'
import { Plus, Refresh, FolderAdd } from '@element-plus/icons-vue'
import { request } from '@newlifex/cube-vue/core/utils/request'
import { getConfig } from '@newlifex/cube-vue/core/configure'

// 文件信息接口
interface FileInfo {
  name: string
  size: string
  modified: string
  type: string
  path: string
  FullName?: string
  Directory?: boolean
  /** 映射后的小写别名，表格模板统一用它判断目录 */
  directory?: boolean
}

// 对话框状态
const showUploadDialog = ref(false)
const showAvatarDialog = ref(false)
const { t } = useI18n()

// 表单数据
const queryForm = reactive({
  r: '',
  sort: 'name',
  message: ''
})

const uploadForm = reactive({
  r: ''
})

// 数据
const fileList = ref<FileInfo[]>([])
/** 剪贴板条目数（复制/移动后显示粘贴按钮） */
const clipboardCount = ref(0)
/** 当前剪贴板是否为移动模式 */
const moveMode = ref(false)

// 加载状态
const loading = reactive({
  list: false,
  tree: false,
  upload: false,
  avatar: false
})

/** 左侧目录树节点 */
interface DirNode {
  path: string
  label: string
  children?: DirNode[]
}

const directoryTree = ref<DirNode[]>([{ path: '', label: '/', children: [] }])
const currentPath = ref('')

/** 压缩包后缀：只有这些文件才提供解压 */
const ARCHIVE_EXT = ['zip', 'rar', '7z', 'tar', 'gz', 'tgz', 'bz2', 'xz'];
/** 不参与压缩的自身压缩包与数据库文件 */
const NO_COMPRESS_EXT = [...ARCHIVE_EXT, 'db', 'bak'];

function extOf(name: string): string {
  const index = name.lastIndexOf('.');
  return index > 0 ? name.slice(index + 1).toLowerCase() : '';
}

/** 目录不压缩；已压缩文件与数据库文件再压缩没有意义 */
function canCompress(row: FileInfo): boolean {
  if (row.directory) return false;
  // 根目录的「..」条目也按目录处理，避免出现压缩根目录
  if (row.name === '..' || row.name === '.') return false;
  return !NO_COMPRESS_EXT.includes(extOf(row.name));
}

/** 只有压缩包可以解压 */
function canDecompress(row: FileInfo): boolean {
  return !row.directory && ARCHIVE_EXT.includes(extOf(row.name));
}

function iconOf(row: FileInfo): string {
  if (ARCHIVE_EXT.includes(extOf(row.name))) return '🗜';
  if (['png', 'jpg', 'jpeg', 'gif', 'bmp', 'webp', 'svg', 'ico'].includes(extOf(row.name))) return '🖼';
  if (['db', 'sqlite', 'bak'].includes(extOf(row.name))) return '🗄';
  return '📄';
}

/** 面包屑：把当前路径按层级拆开 */
const breadcrumbs = computed(() => {
  const parts = currentPath.value.replace(/\\/g, '/').split('/').filter(Boolean);
  const list = [{ path: '', label: '/' }];
  let acc = '';
  for (const part of parts) {
    acc = acc ? `${acc}/${part}` : part;
    list.push({ path: acc, label: part });
  }
  return list;
});

function navigate(path: string) {
  currentPath.value = path;
  queryForm.r = path;
  void getFileList();
  void getDirectoryTree();
}

function onTreeClick(node: DirNode) {
  navigate(node.path);
}

/** 拉取目录树：只展开两层，避免大目录一次拉爆 */
async function getDirectoryTree(path = currentPath.value) {
  loading.tree = true;
  try {
    const data = await request.get('/Admin/File', {
      params: { r: path || undefined, sort: 'name' },
    });
    const body = data as { data?: unknown };
    const items = (Array.isArray(body?.data) ? body.data : Array.isArray(data) ? data : []) as Array<Record<string, unknown>>;
    const children = items
      .filter((item) => item.directory === true && item.name && item.name !== '..')
      .map<DirNode>((item) => ({
        path: String(item.fullName ?? item.raw ?? ''),
        label: String(item.name),
      }));
    directoryTree.value = [{ path: '', label: '/', children }];
  } catch {
    directoryTree.value = [{ path: '', label: '/' }];
  } finally {
    loading.tree = false;
  }
}

// 上传组件引用
const uploadRef = ref()
const avatarUploadRef = ref()

// 上传地址（Admin 区域实体接口，baseUrl 仅主机、不内含 /api，故路径自带 /api 前缀）
const uploadAction = (getConfig().request.baseUrl || '') + '/api/Admin/File/Upload'
const uploadAvatarAction = (getConfig().request.baseUrl || '') + '/api/Admin/File/UploadAvatar'

// 获取文件列表
const getFileList = async () => {
  try {
    loading.list = true

    const data = await request.get('/Admin/File', {
      params: {
        r: queryForm.r || undefined,
        sort: queryForm.sort || undefined,
        message: queryForm.message || undefined
      }
    })

    // 后端返回 FileItem（name/fullName/directory/size/lastWrite），统一映射为表格字段
    const body = data as { data?: unknown }
    const items = (Array.isArray(body?.data) ? body.data : Array.isArray(data) ? data : []) as Array<Record<string, unknown>>
    fileList.value = items.map((item) => {
      const name = String(item.name ?? '')
      const fullName = String(item.fullName ?? item.raw ?? '')
      const directory = item.directory === true
      const ext = name.includes('.') ? name.split('.').pop()?.toUpperCase() || '' : ''
      return {
        name,
        size: String(item.size ?? ''),
        modified: String(item.lastWrite ?? ''),
        type: directory ? t('fileManager.directory') : ext,
        path: fullName,
        FullName: fullName,
        Directory: directory,
      }
    })
  } catch {
    fileList.value = []
  } finally {
    loading.list = false
  }
}

// 刷新文件列表
const refreshFileList = () => {
  getFileList()
}

// 上传文件
const handleUpload = async () => {
  try {
    loading.upload = true

    // 触发上传
    await uploadRef.value.submit()

    showUploadDialog.value = false
    uploadForm.r = ''
    refreshFileList()
  } catch {
    // 错误提示已经在 request 拦截器中自动处理
  } finally {
    loading.upload = false
  }
}

// 上传头像
const handleAvatarUpload = async () => {
  try {
    loading.avatar = true

    // 触发上传
    await avatarUploadRef.value.submit()

    showAvatarDialog.value = false
  } catch {
    // 错误提示已经在 request 拦截器中自动处理
  } finally {
    loading.avatar = false
  }
}

// 下载文件
const handleDownload = async (row: FileInfo) => {
  try {
    // 使用 request 发送下载请求，获取二进制数据
    const blob = (await request.post('/Admin/File/Download',
      { r: row.path },
      {
        responseType: 'blob'
      }
    )) as unknown as Blob

    // 创建下载链接
    const url = window.URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = row.name
    document.body.appendChild(link)
    link.click()
    document.body.removeChild(link)
    window.URL.revokeObjectURL(url)
  } catch {
    // 错误提示已经在 request 拦截器中自动处理
  }
}

// 压缩文件
const handleCompress = async (row: FileInfo) => {
  try {
    await request.post('/Admin/File/Compress', { r: row.path })
    refreshFileList()
  } catch {
    // 错误提示已经在 request 拦截器中自动处理
  }
}

// 解压文件
const handleDecompress = async (row: FileInfo) => {
  try {
    await request.post('/Admin/File/Decompress', { r: row.path })
    refreshFileList()
  } catch {
    // 错误提示已经在 request 拦截器中自动处理
  }
}

/** 进入子目录 */
const enterDirectory = (row: FileInfo) => {
  navigate(row.FullName || row.path)
}

/** 新建文件夹 */
const handleMkdir = async () => {
  try {
    const { value } = await ElMessageBox.prompt(t('fileManager.mkdirPrompt'), t('fileManager.mkdir'), {
      confirmButtonText: t('button.confirm'),
      cancelButtonText: t('button.cancel'),
      inputPattern: /^[^\\/]+$/,
      inputErrorMessage: t('fileManager.invalidName'),
    })
    if (!value) return
    await request.post('/Admin/File/Mkdir', { r: queryForm.r || undefined, name: value.trim() })
    ElMessage.success(t('fileManager.mkdirSuccess'))
    refreshFileList()
  } catch (error) {
    if (error !== 'cancel') {
      // 请求层已提示错误
    }
  }
}

/** 重命名文件或目录 */
const handleRename = async (row: FileInfo) => {
  try {
    const { value } = await ElMessageBox.prompt(t('fileManager.renamePrompt'), t('fileManager.rename'), {
      confirmButtonText: t('button.confirm'),
      cancelButtonText: t('button.cancel'),
      inputValue: row.name,
      inputPattern: /^[^\\/]+$/,
      inputErrorMessage: t('fileManager.invalidName'),
    })
    if (!value || value.trim() === row.name) return
    await request.post('/Admin/File/Rename', { r: row.FullName || row.path, name: value.trim() })
    ElMessage.success(t('fileManager.renameSuccess'))
    refreshFileList()
  } catch (error) {
    if (error !== 'cancel') {
      // 请求层已提示错误
    }
  }
}

/** 复制/移动：先写入服务端剪贴板，再选择目标目录粘贴 */
const handleCopy = async (row: FileInfo, move: boolean) => {
  try {
    await request.post('/Admin/File/Copy', { r: row.FullName || row.path, f: row.name })
    clipboardCount.value = 1
    moveMode.value = move
    ElMessage.success(move ? t('fileManager.moveReady') : t('fileManager.copyReady'))
  } catch {
    // 错误提示已经在 request 拦截器中自动处理
  }
}

/** 粘贴到当前目录（复制或移动） */
const handlePaste = async () => {
  try {
    await request.post(moveMode.value ? '/Admin/File/Move' : '/Admin/File/Paste', { r: queryForm.r || undefined })
    clipboardCount.value = 0
    moveMode.value = false
    ElMessage.success(t('fileManager.pasteSuccess'))
    refreshFileList()
  } catch {
    // 错误提示已经在 request 拦截器中自动处理
  }
}

// 删除文件
const handleDelete = async (row: FileInfo) => {
  try {
    await ElMessageBox.confirm(
      t('fileManager.deleteConfirm', { name: row.name }),
      t('fileManager.confirmDelete'),
      {
        confirmButtonText: t('button.confirm'),
        cancelButtonText: t('button.cancel'),
        type: 'warning',
      }
    )

    await request.post('/Admin/File/Delete', { r: row.FullName || row.path })
    refreshFileList()
  } catch (error) {
    if (error !== 'cancel') {
      // 错误提示已经在 request 拦截器中自动处理
    }
  }
}

// 组件挂载时获取文件列表
onMounted(() => {
  getFileList()
  getDirectoryTree()
})
</script>

<style scoped>
.page-header {
  margin-bottom: 20px;
}

.page-header h1 {
  margin: 0 0 8px 0;
  font-size: 24px;
  font-weight: 500;
}

.page-header p {
  margin: 0;
  color: #666;
  font-size: 14px;
}
.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.file-operations {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 12px;
}

.file-layout {
  display: flex;
  gap: 16px;
  align-items: flex-start;
}

.file-tree {
  flex: 0 0 240px;
  max-height: 560px;
  overflow: auto;
  padding: 8px;
  border-right: 1px solid var(--el-border-color-lighter);
}

.file-tree-title {
  margin-bottom: 8px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.file-main {
  flex: 1;
  min-width: 0;
}

.file-list {
  margin-top: 12px;
}

@media (max-width: 900px) {
  .file-layout {
    flex-direction: column;
  }
  .file-tree {
    flex: none;
    width: 100%;
    border-right: none;
    border-bottom: 1px solid var(--el-border-color-lighter);
  }
}
</style>
