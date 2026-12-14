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
            <!-- 工具条：类型图例与 ACE 一致地做成可点选筛选项，点击只过滤当前列表，不改变目录 -->
            <div class="file-toolbar">
              <div class="file-filter" role="group" :aria-label="t('fileManager.filterByType')">
                <button
                  type="button"
                  class="file-chip"
                  :class="{ 'is-active': activeKind === 'all' }"
                  @click="activeKind = 'all'"
                >
                  {{ t('fileManager.kind.all') }}
                  <span class="file-chip__count">{{ fileCount }}</span>
                </button>
                <button
                  v-for="item in kindsWithCount.kinds"
                  :key="item.kind"
                  type="button"
                  class="file-chip"
                  :class="{ 'is-active': activeKind === item.kind }"
                  :style="{ '--chip-color': item.color }"
                  @click="activeKind = activeKind === item.kind ? 'all' : item.kind"
                >
                  <el-icon><component :is="item.icon" /></el-icon>
                  {{ t(`fileManager.kind.${item.kind}`) }}
                  <span class="file-chip__count">{{ item.count }}</span>
                </button>
              </div>
              <span class="file-summary">{{ t('fileManager.currentDirectoryCount', { count: fileList.length }) }}</span>
            </div>

            <el-table :data="visibleFiles" key="kind-table" :row-key="rowKeyOf" style="width: 100%" class="file-table">
              <el-table-column :label="t('fileManager.fileName')" min-width="320">
                <template #default="{ row }">
                  <!-- 目录用实心文件夹图标进入；文件按类型着色，名称过长省略，悬停显示全名 -->
                  <button
                    v-if="row.type === 'dir'"
                    type="button"
                    class="file-name file-name--dir"
                    :title="row.name"
                    @click="enterDirectory(row)"
                  >
                    <span class="file-kind-icon file-kind-icon--dir" v-html="FOLDER_FILLED_SVG" />
                    <span class="file-name__text">{{ row.name }}</span>
                    <el-icon class="file-name__go"><ArrowRight /></el-icon>
                  </button>
                  <span v-else class="file-name" :title="row.name" :style="{ '--kind-color': kindOf(row).color }">
                    <el-icon class="file-kind-icon"><component :is="kindOf(row).icon" /></el-icon>
                    <span class="file-name__text">{{ row.name }}</span>
                  </span>
                </template>
              </el-table-column>
              <el-table-column prop="size" :label="t('fileManager.size')" width="110">
                <template #default="{ row }">
                  <span class="file-size">{{ row.size || '—' }}</span>
                </template>
              </el-table-column>
              <el-table-column prop="modified" :label="t('fileManager.modified')" width="180">
                <template #default="{ row }">
                  <span class="file-time">{{ formatTime(row.modified) }}</span>
                </template>
              </el-table-column>
              <el-table-column :label="t('fileManager.type')" width="120">
                <template #default="{ row }">
                  <span v-if="row.type !== 'dir'" class="file-type" :style="{ '--kind-color': kindOf(row).color }">
                    {{ row.type || t('fileManager.kind.other') }}
                  </span>
                  <span v-else class="file-type-dir">{{ t('fileManager.directory') }}</span>
                </template>
              </el-table-column>
              <el-table-column :label="t('common.actions')" width="440" fixed="right">
                <template #default="{ row }">
                  <!-- 图标+小号文字，7 个动作在 440px 内一行排开，不再换行挤压 -->
                  <span class="file-actions">
                    <el-button v-if="row.type !== 'dir'" size="small" link type="primary" :icon="Download" @click="handleDownload(row)">
                      {{ t('fileManager.download') }}
                    </el-button>
                    <el-button v-if="canCompress(row)" size="small" link type="primary" :icon="SetUp" @click="handleCompress(row)">
                      {{ t('fileManager.compress') }}
                    </el-button>
                    <el-button v-if="canDecompress(row)" size="small" link type="primary" :icon="FolderOpened" @click="handleDecompress(row)">
                      {{ t('fileManager.decompress') }}
                    </el-button>
                    <el-button size="small" link type="primary" :icon="CopyDocument" @click="handleCopy(row, false)">
                      {{ t('fileManager.copy') }}
                    </el-button>
                    <el-button size="small" link type="primary" :icon="Rank" @click="handleCopy(row, true)">
                      {{ t('fileManager.move') }}
                    </el-button>
                    <el-button size="small" link type="primary" :icon="EditPen" @click="handleRename(row)">
                      {{ t('fileManager.rename') }}
                    </el-button>
                    <el-button size="small" link type="danger" :icon="Delete" @click="handleDelete(row)">
                      {{ t('button.delete') }}
                    </el-button>
                  </span>
                </template>
              </el-table-column>
              <template #empty>
                <el-empty
                  :description="activeKind === 'all' ? t('fileManager.emptyDirectory') : t('fileManager.emptyFiltered')"
                  :image-size="80"
                />
              </template>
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
import { ref, reactive, computed, onMounted, type Component } from 'vue'
import { useI18n } from 'vue-i18n'
import { ElMessageBox } from 'element-plus'
import { ElMessage } from 'element-plus'
import {
  Plus,
  Refresh,
  FolderAdd,
  ArrowRight,
  Download,
  FolderOpened,
  CopyDocument,
  Rank,
  EditPen,
  Delete,
  Picture,
  Document,
  Tickets,
  VideoPlay,
  Headset,
  SetUp,
} from '@element-plus/icons-vue'
import { request } from '@newlifex/cube-vue/core/utils/request'
import { getConfig } from '@newlifex/cube-vue/core/configure'

/** Element Plus 的 Folder 是描边图标，目录行用内联 SVG 的实心文件夹更接近 ACE 的辨识度 */
const FOLDER_FILLED_SVG =
  '<svg viewBox="0 0 1024 1024" xmlns="http://www.w3.org/2000/svg" aria-hidden="true"><path fill="currentColor" d="M880 298.4H521L403.7 186.2a8.15 8.15 0 0 0-5.5-2.2H144c-17.7 0-32 14.3-32 32v592c0 17.7 14.3 32 32 32h736c17.7 0 32-14.3 32-32V330.4c0-17.7-14.3-32-32-32z"/></svg>'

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

/** 文件类型分组：图标 + 颜色，参考 ACE 让列表一眼分出图片/压缩包/文档/媒体/代码 */
interface FileKind {
  kind: string
  icon: Component
  color: string
  exts: string[]
}

const FILE_KINDS: FileKind[] = [
  {
    kind: 'image',
    icon: Picture,
    color: 'var(--el-color-success)',
    exts: ['png', 'jpg', 'jpeg', 'gif', 'bmp', 'webp', 'svg', 'ico', 'tif', 'tiff'],
  },
  {
    kind: 'archive',
    icon: Tickets,
    color: 'var(--el-color-warning)',
    exts: [...ARCHIVE_EXT, 'zipx', 'jar'],
  },
  {
    kind: 'document',
    icon: Document,
    color: 'var(--el-color-primary)',
    exts: ['doc', 'docx', 'xls', 'xlsx', 'ppt', 'pptx', 'pdf', 'txt', 'md', 'csv', 'json', 'xml', 'html', 'htm'],
  },
  {
    kind: 'media',
    icon: VideoPlay,
    color: 'var(--el-color-info)',
    exts: ['mp4', 'avi', 'mov', 'mkv', 'flv', 'mp3', 'wav', 'flac', 'ogg'],
  },
  {
    kind: 'code',
    icon: Headset,
    color: 'var(--el-color-danger)',
    exts: ['cs', 'js', 'ts', 'vue', 'css', 'scss', 'sql', 'py', 'java', 'go', 'yml', 'yaml', 'config'],
  },
]

const KIND_FALLBACK: Omit<FileKind, 'exts'> = { kind: 'other', icon: Document, color: 'var(--el-text-color-secondary)' }

/** 按扩展名归类，未命中归为「其它」 */
function kindOf(row: FileInfo): Omit<FileKind, 'exts'> {
  if (row.type === 'dir') return FILE_KINDS[0]
  const ext = extOf(row.name)
  return FILE_KINDS.find((item) => item.exts.includes(ext)) ?? KIND_FALLBACK
}

/** 当前类型筛选，all 表示不过滤 */
const activeKind = ref('all')

/** 筛选条：只列出当前目录里实际出现的文件类型，并带上数量 */
const kindsWithCount = computed(() => {
  const counts = new Map<string, number>()
  let total = 0
  for (const item of fileList.value) {
    if (item.type === 'dir') continue
    total++
    const kind = kindOf(item).kind
    counts.set(kind, (counts.get(kind) ?? 0) + 1)
  }
  return { total, kinds: FILE_KINDS.filter((item) => counts.has(item.kind)).map((item) => ({ ...item, count: counts.get(item.kind) ?? 0 })) }
})

/** 表格数据：目录始终显示，文件按选中类型过滤 */
const visibleFiles = computed(() => {
  const kind = activeKind.value
  return kind === 'all' ? fileList.value : fileList.value.filter((item) => item.type === 'dir' || kindOf(item).kind === kind)
})

/**
 * 行主键：类型筛选会增减行，Element Plus 按主键复用行状态；
 * 只用路径时，文件行换成目录行（或反之）会沿用旧的单元格渲染，导致目录显示成文件图标。
 */
function rowKeyOf(row: FileInfo): string {
  return `${row.type}:${row.path}`
}

/** 「全部」数量只统计文件，避免与类型 chip 数量口径不一致（目录始终显示，不计入筛选） */
const fileCount = computed(() => kindsWithCount.value.total)

/** 后端时间为 ISO 字符串时转成本地可读格式，无法解析时原样显示 */
function formatTime(value: string): string {
  if (!value) return '—'
  const date = new Date(value)
  if (Number.isNaN(date.getTime())) return value
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(date.getHours())}:${pad(date.getMinutes())}`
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
  activeKind.value = 'all';
  void getFileList();
}

function onTreeClick(node: DirNode) {
  navigate(node.path);
}

/** 拉取目录树：只展开根目录一层，避免大目录一次拉爆；当前目录的加载状态与列表共用 */
async function getDirectoryTree(path = currentPath.value) {
  loading.tree = true;
  try {
    // 目录树一次只看根目录：传当前路径会把子目录当成根节点，层级越点越错
    const data = await request.get('/Admin/File', {
      params: { sort: 'name' },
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

    // 后端返回 FileItem（name/fullName/directory/size/lastWrite/type），统一映射为表格字段
    const body = data as { data?: unknown }
    const items = (Array.isArray(body?.data) ? body.data : Array.isArray(data) ? data : []) as Array<Record<string, unknown>>
    fileList.value = items.map((item) => {
      const name = String(item.name ?? '')
      const fullName = String(item.fullName ?? item.raw ?? '')
      const directory = item.directory === true
      return {
        name,
        size: String(item.size ?? ''),
        modified: String(item.lastWrite ?? ''),
        type: directory ? 'dir' : String(item.type ?? ''),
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

// 刷新文件列表：目录树与列表同步刷新，增删目录后树也保持一致
const refreshFileList = () => {
  getFileList()
  getDirectoryTree()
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

/* 文件类型筛选条：参考 ACE 的按类型视图，做成可点选 chip，扫一眼就能分出图片/压缩包/文档/媒体/代码 */
.file-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px 16px;
  margin-bottom: 10px;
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
  font-size: 12px;
  line-height: 20px;
  cursor: pointer;
  transition: background-color 0.15s, border-color 0.15s;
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

.file-chip__count {
  color: var(--el-text-color-secondary);
  font-variant-numeric: tabular-nums;
}

.file-summary {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.file-kind-icon {
  display: inline-flex;
  flex-shrink: 0;
  width: 18px;
  height: 18px;
  color: var(--kind-color);
}

.file-kind-icon--dir {
  width: 20px;
  height: 20px;
  color: var(--el-color-primary);
}

.file-kind-icon svg {
  width: 100%;
  height: 100%;
}

.file-name {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
  max-width: 100%;
  vertical-align: middle;
}

.file-name--dir {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
  max-width: 100%;
  padding: 0;
  border: none;
  background: transparent;
  color: var(--el-text-color-primary);
  font-size: inherit;
  text-align: left;
  cursor: pointer;
}

.file-name__go {
  flex-shrink: 0;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
  opacity: 0;
  transition: opacity 0.15s, color 0.15s;
}

.file-name--dir:hover .file-name__go {
  color: var(--el-color-primary);
  opacity: 1;
}

.file-name--dir:hover .file-name__text {
  color: var(--el-color-primary);
  text-decoration: underline;
}

.file-name__icon {
  flex-shrink: 0;
  color: var(--kind-color);
  font-size: 18px;
}

.file-name__text {
  overflow: hidden;
  white-space: nowrap;
  text-overflow: ellipsis;
}

.file-size,
.file-time {
  color: var(--el-text-color-regular);
  font-variant-numeric: tabular-nums;
}

.file-type {
  color: var(--kind-color);
  font-size: 12px;
  font-weight: 500;
}

.file-type-dir {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.file-actions {
  display: inline-flex;
  flex-wrap: nowrap;
  align-items: center;
  gap: 2px;
}

.file-actions .el-button + .el-button {
  margin-left: 0;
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
