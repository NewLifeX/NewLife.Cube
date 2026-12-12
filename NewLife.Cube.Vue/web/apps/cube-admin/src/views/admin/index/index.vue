<template>
  <div v-loading="loading.system" class="sys-page">
    <!-- 运行监控：指标卡 + 内存曲线，数据由 /Admin/Index/meta 的 cards/charts 声明驱动 -->
    <CardRow :items="visualCards" :charts="visualCharts" api="/api/Admin/Index" :query="{}" />
    <ChartBoard :items="visualCharts" api="/api/Admin/Index" :query="{}" />

    <div class="page-header">
      <h1>{{ t('adminHome.title') }}</h1>
      <div class="actions">
        <el-button size="small" @click="refreshAll">
          <el-icon><Refresh /></el-icon>
          {{ t('grid.refresh') }}
        </el-button>
      </div>
    </div>

    <el-alert v-if="loadError" :title="loadError" type="error" show-icon :closable="false" />

    <el-card v-else class="info-card" shadow="never">
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item :label="t('adminHome.labelSystem')">
          {{ text('applicationTitle') }}
          <el-link type="primary" class="inline-link" @click="openDialog('session')">{{ t('adminHome.sessionList') }}</el-link>
          <el-link type="primary" class="inline-link" @click="openDialog('assemblies')">{{ t('adminHome.assemblyList') }}</el-link>
          <el-link type="primary" class="inline-link" @click="openDialog('modules')">{{ t('adminHome.moduleList') }}</el-link>
          <el-link type="primary" class="inline-link" @click="openDialog('vars')">{{ t('adminHome.serverVars') }}</el-link>
        </el-descriptions-item>
        <el-descriptions-item :label="t('adminHome.labelDirectory')">
          {{ text('path') }}
        </el-descriptions-item>

        <el-descriptions-item :label="t('adminHome.labelDotnetVersion')">
          {{ text('version') }}
        </el-descriptions-item>
        <el-descriptions-item :label="t('adminHome.labelApplication')">
          <span :title="text('application')">{{ text('application') }}</span>
        </el-descriptions-item>

        <el-descriptions-item :label="t('adminHome.labelOs')">
          {{ [text('os'), text('osVersion')].filter(Boolean).join(' ') }}
        </el-descriptions-item>
        <el-descriptions-item :label="t('adminHome.labelMachineUser')">
          {{ [text('machineProduct'), text('machineName')].filter(Boolean).join(', ') || '-' }}
        </el-descriptions-item>

        <el-descriptions-item :label="t('adminHome.labelProcessor')">
          {{ text('cpu') }}
        </el-descriptions-item>
        <el-descriptions-item :label="t('adminHome.labelServerTime')">
          {{ [text('serverTime'), t('adminHome.upTime', { up: text('openTime') })].join(', ') }}
        </el-descriptions-item>

        <el-descriptions-item :label="t('adminHome.labelMemory')">
          {{ text('memory') }}
        </el-descriptions-item>
        <el-descriptions-item :label="t('adminHome.labelProcessTime')">
          {{ text('processTime') }}
        </el-descriptions-item>

        <el-descriptions-item :label="t('adminHome.labelAddress')">
          <span class="addr">
            <span :title="t('adminHome.labelHost')">{{ text('host') }}</span>
            <span :title="t('adminHome.labelLocal')">{{ text('local') }}</span>
            <span :title="t('adminHome.labelRemote')">[{{ text('remote') }}]</span>
            <span v-if="realIp" :title="t('adminHome.labelReal')">[{{ realIp }}]</span>
          </span>
        </el-descriptions-item>
        <el-descriptions-item :label="t('adminHome.labelSession')">
          {{ text('gc') }}
        </el-descriptions-item>
      </el-descriptions>
    </el-card>

    <!-- 程序集：常驻显示，便于判断是否最新版本 -->
    <el-card class="table-card" shadow="never">
      <template #header>
        <div class="card-header">
          <span>{{ t('adminHome.assemblyList') }}</span>
          <div class="card-tools">
            <el-input
              v-model="assemblyModel"
              :placeholder="t('adminHome.filterAssemblies')"
              size="small"
              clearable
              style="width: 200px"
              @change="getAssemblyList"
            />
            <el-checkbox v-model="assemblyAll" size="small" @change="getAssemblyList">
              {{ t('adminHome.allAssemblies') }}
            </el-checkbox>
          </div>
        </div>
      </template>

      <el-table v-loading="loading.assemblies" :data="assemblies" size="small" max-height="520">
        <el-table-column prop="name" :label="t('adminHome.assemblyName')" min-width="150" show-overflow-tooltip />
        <el-table-column prop="title" :label="t('adminHome.assemblyTitle')" min-width="160" show-overflow-tooltip />
        <el-table-column prop="fileVersion" :label="t('adminHome.fileVersion')" min-width="120" show-overflow-tooltip />
        <el-table-column prop="version" :label="t('adminHome.assemblyVersion')" min-width="120" show-overflow-tooltip />
        <el-table-column prop="compileTime" :label="t('adminHome.compileTime')" min-width="150">
          <template #default="{ row }">{{ formatDateTime(row.compileTime) }}</template>
        </el-table-column>
        <el-table-column prop="description" :label="t('adminHome.description')" min-width="300" show-overflow-tooltip />
      </el-table>
    </el-card>

    <!-- 会话 / 变量 / 模块：点击后弹窗查看 -->
    <el-dialog v-model="dialogs.session" :title="t('adminHome.sessionList')" width="760px" append-to-body>
      <el-table :data="sessionItems" size="small" max-height="60vh">
        <el-table-column prop="name" :label="t('adminHome.attrName')" width="240" show-overflow-tooltip />
        <el-table-column prop="value" :label="t('adminHome.value')" show-overflow-tooltip />
      </el-table>
      <el-empty v-if="!sessionItems.length" :description="t('adminHome.noData')" :image-size="60" />
    </el-dialog>

    <el-dialog v-model="dialogs.vars" :title="t('adminHome.serverVars')" width="900px" append-to-body>
      <el-tabs v-model="varTab">
        <el-tab-pane :label="t('adminHome.serverHeaders')" name="server">
          <el-table :data="serverHeaders" size="small" max-height="55vh">
            <el-table-column prop="name" :label="t('adminHome.headerName')" width="240" show-overflow-tooltip />
            <el-table-column prop="value" :label="t('adminHome.value')" show-overflow-tooltip />
          </el-table>
        </el-tab-pane>
        <el-tab-pane :label="t('adminHome.requestInfo')" name="request">
          <el-table :data="requestInfo" size="small" max-height="55vh">
            <el-table-column prop="name" :label="t('adminHome.attrName')" width="240" show-overflow-tooltip />
            <el-table-column prop="value" :label="t('adminHome.value')" show-overflow-tooltip>
              <template #default="{ row }">{{ formatRequestValue(row.value) }}</template>
            </el-table-column>
          </el-table>
        </el-tab-pane>
      </el-tabs>
    </el-dialog>

    <el-dialog v-model="dialogs.modules" :title="t('adminHome.moduleList')" width="1000px" append-to-body>
      <div class="dialog-toolbar">
        <el-input
          v-model="processModel"
          :placeholder="t('adminHome.filterModules')"
          size="small"
          clearable
          style="width: 220px"
          @change="getProcessList"
        />
      </div>
      <el-table v-loading="loading.processes" :data="processes" size="small" max-height="60vh">
        <el-table-column prop="name" :label="t('adminHome.fileName')" min-width="180" show-overflow-tooltip />
        <el-table-column prop="productName" :label="t('adminHome.productName')" min-width="150" show-overflow-tooltip />
        <el-table-column prop="companyName" :label="t('adminHome.companyName')" min-width="120" show-overflow-tooltip />
        <el-table-column prop="version" :label="t('adminHome.version')" width="110" />
        <el-table-column prop="size" :label="t('fileManager.size')" width="100" align="right">
          <template #default="{ row }">{{ formatFileSize(row.size) }}</template>
        </el-table-column>
        <el-table-column prop="fileName" :label="t('adminHome.fullPath')" min-width="280" show-overflow-tooltip />
      </el-table>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { Refresh } from '@element-plus/icons-vue'
import { request } from '@newlifex/cube-vue/core/utils/request'
import { unwrapApiData } from '@newlifex/cube-vue/core/utils/response'
import CardRow from '@newlifex/cube-vue/core/views/components/CardRow.vue';
import ChartBoard from '@newlifex/cube-vue/core/views/components/ChartBoard.vue';
import type { CubeCardItem, CubeChartItem } from '@newlifex/cube-vue/core/engine/types';

// 系统信息接口
interface SystemInfo {
  [key: string]: string | number | boolean | null | undefined // 支持动态字段
}

interface ServerVar {
  name: string
  value: string
}

interface RequestInfoItem {
  name: string
  value: string | number | boolean | object | null
}

interface ProcessInfo {
  name: string
  companyName: string
  productName: string
  description: string
  version: string
  size: number
  fileName: string
}

interface AssemblyInfo {
  name: string
  title: string
  description: string
  fileVersion: string
  version: string
  compileTime: string
  location: string
}

// 数据
const systemInfo = reactive<SystemInfo>({})
const { t } = useI18n()

const loadError = ref('')
const realIp = ref('')
const serverHeaders = ref<ServerVar[]>([])
const requestInfo = ref<RequestInfoItem[]>([])
const sessionItems = ref<ServerVar[]>([])
const processes = ref<ProcessInfo[]>([])
const assemblies = ref<AssemblyInfo[]>([])

// UI状态
const varTab = ref('server')
const dialogs = reactive({ session: false, vars: false, modules: false, assemblies: false })
// 筛选参数
const processModel = ref('')
const assemblyModel = ref('')
const assemblyAll = ref(false)

// 加载状态
const loading = reactive({
  system: false,
  serverVars: false,
  processes: false,
  assemblies: false
})

/** 可视化区声明：由后端 /Admin/Index/meta 下发，本页只负责在首屏取一次 */
const visualCards = ref<CubeCardItem[]>([])
const visualCharts = ref<CubeChartItem[]>([])

const loadVisual = async () => {
  try {
    const data = unwrapApiData<{ cards?: CubeCardItem[]; charts?: CubeChartItem[] }>(
      await request.get('/Admin/Index/meta'),
    )
    visualCards.value = data?.cards ?? []
    visualCharts.value = data?.charts ?? []
  } catch {
    visualCards.value = []
    visualCharts.value = []
  }
}

/** 取系统信息里的文本值，缺失统一显示占位符 */
const text = (key: string): string => {
  const value = systemInfo[key]
  if (value === null || value === undefined || value === '') return '-'
  return String(value)
}

// 格式化文件大小
const formatFileSize = (bytes: number): string => {
  if (bytes === 0) return '0 B'

  const k = 1024
  const sizes = ['B', 'KB', 'MB', 'GB', 'TB']
  const i = Math.floor(Math.log(bytes) / Math.log(k))

  return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i]
}

// 格式化日期时间
const formatDateTime = (dateTime: string): string => {
  if (!dateTime) return t('adminHome.unknown')

  try {
    const date = new Date(dateTime)
    // 检查是否为有效日期
    if (isNaN(date.getTime())) return dateTime

    // 如果是默认的 2000-01-01 这种日期，显示为“未知”
    if (date.getFullYear() === 2000 && date.getMonth() === 0 && date.getDate() === 1) {
      return t('adminHome.unknown')
    }

    return date.toLocaleString(undefined, {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit'
    })
  } catch {
    return dateTime
  }
}

// 刷新整页（系统信息 + 程序集）
const refreshAll = async () => {
  loading.system = true
  loadError.value = ''
  await Promise.all([getMainInfo(), getAssemblyList()])
  loading.system = false
}

// 打开弹窗时按需加载对应数据
const openDialog = async (name: 'session' | 'vars' | 'modules' | 'assemblies') => {
  dialogs[name] = true
  if (name === 'vars') await getServerVarList()
  if (name === 'modules') await getProcessList()
  if (name === 'session') await getSessionList()
}

// 获取主要信息（系统信息）
const getMainInfo = async () => {
  try {
    const data = unwrapApiData<Record<string, unknown>>(await request.get('/Admin/Index/Main'))

    // 直接使用 API 返回的所有字段，不进行固定字段映射
    Object.keys(systemInfo).forEach(key => {
      delete systemInfo[key]
    })

    if (data && typeof data === 'object') {
      Object.keys(data).forEach(key => {
        if (data[key] !== null && data[key] !== undefined) {
          systemInfo[key] = data[key] as string | number | boolean | null
        }
      })
    }

    // 反向代理后 RemoteIpAddress 是代理地址，真实客户端 IP 由 X-Forwarded-For 等给出，两者不同才额外展示
    const real = systemInfo['userHost']
    realIp.value = real && String(real) !== String(systemInfo['remote'] ?? '').split(':')[0] ? String(real) : ''
  } catch (error) {
    console.error('Failed to load the main info:', error)
    loadError.value = t('serverInfo.loadFailed')
  }
}

// 获取会话列表
const getSessionList = async () => {
  try {
    const data = unwrapApiData<{ session?: ServerVar[]; extra?: ServerVar[] }>(
      await request.get('/Admin/Index/SessionList'),
    )
    const items = [...(data?.session ?? []), ...(data?.extra ?? [])]
    sessionItems.value = items.map(e => ({ name: e.name ?? '', value: e.value ?? '' }))
  } catch {
    sessionItems.value = []
  }
}

// 获取服务器变量列表
const getServerVarList = async () => {
  try {
    loading.serverVars = true

    const data = unwrapApiData<{
      server?: Array<{ name?: string; value?: string }>;
      request?: Array<{ name?: string; value?: string | number | boolean | object | null }>;
    }>(await request.get('/Admin/Index/ServerVarList'))

    serverHeaders.value = (data?.server ?? []).map(item => ({
      name: item.name || '',
      value: item.value || ''
    }))
    requestInfo.value = (data?.request ?? []).map(item => ({
      name: item.name || '',
      value: item.value ?? ''
    }))
  } catch {
    serverHeaders.value = []
    requestInfo.value = []
  } finally {
    loading.serverVars = false
  }
}

// 获取进程列表
const getProcessList = async () => {
  try {
    loading.processes = true

    // model 为空也要显式传参：后端 [ApiController] 对非可空参数做隐式必填校验
    const data = unwrapApiData<ProcessInfo[]>(await request.get('/Admin/Index/ProcessList', {
      params: { model: processModel.value }
    }))

    if (Array.isArray(data)) {
      processes.value = data
    } else {
      processes.value = []
    }
  } catch {
    processes.value = []
  } finally {
    loading.processes = false
  }
}

// 获取程序集列表
const getAssemblyList = async () => {
  try {
    loading.assemblies = true

    const data = unwrapApiData<AssemblyInfo[]>(await request.get('/Admin/Index/AssemblyList', {
      params: { model: assemblyAll.value ? 'All' : assemblyModel.value }
    }))

    if (Array.isArray(data)) {
      assemblies.value = data
    } else {
      assemblies.value = []
    }
  } catch {
    assemblies.value = []
  } finally {
    loading.assemblies = false
  }
}

// 格式化请求值
const formatRequestValue = (value: string | number | boolean | object | null): string => {
  if (value === null || value === undefined) {
    return t('adminHome.empty')
  }

  if (typeof value === 'boolean') {
    return value ? t('common.yes') : t('common.no')
  }

  if (typeof value === 'number') {
    return value.toString()
  }

  if (typeof value === 'object') {
    try {
      // 特殊处理某些对象结构
      if (value && typeof value === 'object') {
        const obj = value as Record<string, string | number | boolean>

        // 处理 PathBase/Path 这种结构
        if ('value' in obj && 'hasValue' in obj) {
          const hasValue = obj.hasValue as boolean
          if (hasValue) {
            return String(obj.value) || t('adminHome.empty')
          } else {
            return t('adminHome.empty')
          }
        }

        // 处理 Host 这种复杂结构
        if ('host' in obj && 'port' in obj) {
          return `${obj.host}:${obj.port}`
        }

        // 其他对象显示JSON
        return JSON.stringify(value, null, 0)
      }

      return JSON.stringify(value, null, 0)
    } catch {
      return String(value) || t('adminHome.empty')
    }
  }

  return String(value) || t('adminHome.empty')
}

// 组件挂载：只加载首屏需要的信息，变量/模块/会话按打开弹窗时再取
onMounted(() => {
  void loadVisual()
  void refreshAll()
})
</script>

<style scoped>
.sys-page {
  padding-bottom: 24px;
}

.page-header {
  margin-bottom: 16px;
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.page-header h1 {
  margin: 0;
  font-size: 20px;
  font-weight: 500;
}

.info-card,
.table-card {
  margin-bottom: 16px;
}

.inline-link {
  margin-left: 10px;
  font-size: 12px;
}

.addr span {
  margin-right: 6px;
}

.card-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.card-tools {
  display: flex;
  align-items: center;
  gap: 12px;
}

.dialog-toolbar {
  margin-bottom: 12px;
}
</style>
