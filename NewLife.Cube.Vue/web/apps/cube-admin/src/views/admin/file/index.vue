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

      <div class="file-operations">
        <el-form :model="queryForm" inline>
          <el-form-item :label="t('fileManager.path')">
            <el-input
              v-model="queryForm.r"
              :placeholder="t('fileManager.pathHint')"
              style="width: 300px"
            />
          </el-form-item>
          <el-form-item :label="t('fileManager.sort')">
            <el-select v-model="queryForm.sort" :placeholder="t('fileManager.sortHint')" style="width: 120px">
              <el-option :label="t('common.name')" value="name" />
              <el-option :label="t('fileManager.size')" value="size" />
              <el-option :label="t('fileManager.time')" value="time" />
            </el-select>
          </el-form-item>
          <el-form-item>
            <el-button type="primary" @click="getFileList">{{ t('button.search') }}</el-button>
          </el-form-item>
        </el-form>
      </div>

      <div class="file-list" v-loading="loading.list">
        <el-table :data="fileList" style="width: 100%">
          <el-table-column :label="t('fileManager.fileName')" min-width="220">
            <template #default="{ row }">
              <el-button v-if="row.directory" link type="primary" @click="enterDirectory(row)">
                📁 {{ row.name }}
              </el-button>
              <span v-else>📄 {{ row.name }}</span>
            </template>
          </el-table-column>
          <el-table-column prop="size" :label="t('fileManager.size')" width="110" />
          <el-table-column prop="modified" :label="t('fileManager.modified')" width="180" />
          <el-table-column prop="type" :label="t('fileManager.type')" width="100" />
          <el-table-column :label="t('common.actions')" width="520">
            <template #default="{ row }">
              <el-button v-if="!row.directory" size="small" @click="handleDownload(row)">
                {{ t('fileManager.download') }}
              </el-button>
              <el-button size="small" @click="handleCompress(row)">
                {{ t('fileManager.compress') }}
              </el-button>
              <el-button size="small" @click="handleDecompress(row)">
                {{ t('fileManager.decompress') }}
              </el-button>
              <el-button size="small" @click="handleCopy(row, false)">
                {{ t('fileManager.copy') }}
              </el-button>
              <el-button size="small" @click="handleCopy(row, true)">
                {{ t('fileManager.move') }}
              </el-button>
              <el-button size="small" @click="handleRename(row)">
                {{ t('fileManager.rename') }}
              </el-button>
              <el-button size="small" type="danger" @click="handleDelete(row)">
                {{ t('button.delete') }}
              </el-button>
            </template>
          </el-table-column>
        </el-table>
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
import { ref, reactive, onMounted } from 'vue'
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
  upload: false,
  avatar: false
})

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
  queryForm.r = row.FullName || row.path
  getFileList()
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
  margin-bottom: 20px;
}

.file-list {
  margin-top: 20px;
}
</style>
