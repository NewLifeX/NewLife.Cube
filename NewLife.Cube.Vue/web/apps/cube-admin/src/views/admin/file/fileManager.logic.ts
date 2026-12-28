/** 文件管理页的纯数据转换、目录树与筛选逻辑（不依赖 Vue / DOM，便于单测） */

export type FileSort = 'name' | 'size' | 'lastwrite';

export type FileKindKey = 'image' | 'archive' | 'document' | 'media' | 'code' | 'other';

export type FileKindFilterValue = FileKindKey | 'all';

export type FileRowAction =
  | 'download'
  | 'compress'
  | 'decompress'
  | 'copy'
  | 'move'
  | 'rename'
  | 'delete';

export interface FileEntry {
  name: string;
  size: string;
  modified: string;
  type: string;
  path: string;
  isDirectory: boolean;
  isParent: boolean;
}

export interface FileKindCount {
  kind: FileKindKey;
  count: number;
}

export interface FileKindCounts {
  total: number;
  kinds: FileKindCount[];
}

export interface Breadcrumb {
  path: string;
  label: string;
}

export interface DirectoryTreeNode {
  key: string;
  path: string;
  label: string;
  parentKey: string | null;
  childKeys: string[];
  loaded: boolean;
  loading: boolean;
}

export type DirectoryTreeState = Record<string, DirectoryTreeNode>;

export interface DirectoryTreeRow extends DirectoryTreeNode {
  depth: number;
  expanded: boolean;
  hasChildren: boolean;
}

export const ARCHIVE_EXTENSIONS: readonly string[] = [
  'zip',
  'rar',
  '7z',
  'tar',
  'gz',
  'tgz',
  'bz2',
  'xz',
];

/** 已压缩或数据库文件再次压缩没有意义，目录不参与压缩 */
const NO_COMPRESS_EXTENSIONS = [...ARCHIVE_EXTENSIONS, 'db', 'bak'];

const KIND_ORDER: FileKindKey[] = ['image', 'archive', 'document', 'media', 'code', 'other'];

const KIND_EXTENSIONS: Record<Exclude<FileKindKey, 'other'>, readonly string[]> = {
  image: ['png', 'jpg', 'jpeg', 'gif', 'bmp', 'webp', 'svg', 'ico', 'tif', 'tiff'],
  archive: [...ARCHIVE_EXTENSIONS, 'zipx', 'jar'],
  document: [
    'doc',
    'docx',
    'xls',
    'xlsx',
    'ppt',
    'pptx',
    'pdf',
    'txt',
    'md',
    'csv',
    'json',
    'xml',
    'html',
    'htm',
  ],
  media: ['mp4', 'avi', 'mov', 'mkv', 'flv', 'mp3', 'wav', 'flac', 'ogg'],
  code: [
    'cs',
    'js',
    'ts',
    'vue',
    'css',
    'scss',
    'sql',
    'py',
    'java',
    'go',
    'yml',
    'yaml',
    'config',
  ],
};

/** 根目录节点键；带 d: 前缀，避免目录名与对象原型属性冲突 */
export const ROOT_TREE_KEY = treeKeyOf('');

export function extOf(name: string): string {
  const index = name.lastIndexOf('.');
  return index > 0 ? name.slice(index + 1).toLowerCase() : '';
}

/** 文件按扩展名归类；目录或不带扩展名的文件由调用方单独处理 */
export function kindOf(name: string): FileKindKey {
  const ext = extOf(name);
  for (const kind of KIND_ORDER) {
    if (kind === 'other') continue;
    if (KIND_EXTENSIONS[kind].includes(ext)) return kind;
  }
  return 'other';
}

/** 后端 /Admin/File 返回的目录使用相对路径，统一为无首尾斜杠的正斜杠路径 */
export function normalizeDirectoryPath(value: unknown): string {
  return String(value ?? '')
    .replace(/\\/g, '/')
    .split('/')
    .filter((part) => part.length > 0 && part !== '.')
    .join('/');
}

export function joinDirectoryPath(parent: string, name: string): string {
  const normalizedParent = normalizeDirectoryPath(parent);
  return normalizedParent ? `${normalizedParent}/${name}` : name;
}

export function parentDirectoryPath(path: string): string {
  const parts = normalizeDirectoryPath(path).split('/').filter(Boolean);
  parts.pop();
  return parts.join('/');
}

/** 从根到目标的目录链，用于展开当前目录的全部祖先并保持目录树可见 */
export function directoryTrail(path: string): string[] {
  const normalized = normalizeDirectoryPath(path);
  if (!normalized) return [''];
  const trail = [''];
  let current = '';
  for (const part of normalized.split('/')) {
    current = joinDirectoryPath(current, part);
    trail.push(current);
  }
  return trail;
}

/** 目录树节点主键；Windows 路径大小写不敏感，树内统一用小写键去重 */
export function treeKeyOf(path: string): string {
  return `d:${normalizeDirectoryPath(path).toLowerCase()}`;
}

export function buildBreadcrumbs(path: string, rootLabel = '/'): Breadcrumb[] {
  const list: Breadcrumb[] = [{ path: '', label: rootLabel }];
  let current = '';
  for (const part of normalizeDirectoryPath(path).split('/').filter(Boolean)) {
    current = joinDirectoryPath(current, part);
    list.push({ path: current, label: part });
  }
  return list;
}

function isParentName(name: string): boolean {
  return name === '..' || name === '../';
}

function extractRawItems(response: unknown): unknown[] {
  if (Array.isArray(response)) return response;
  if (response && typeof response === 'object') {
    const data = (response as { data?: unknown }).data;
    if (Array.isArray(data)) return data;
  }
  return [];
}

/** 列表接口同时存在两种历史响应形态（业务体 / 裸数组），这里统一为表格条目 */
export function normalizeFileEntries(response: unknown): FileEntry[] {
  const entries: FileEntry[] = [];
  for (const raw of extractRawItems(response)) {
    if (!raw || typeof raw !== 'object') continue;
    const item = raw as Record<string, unknown>;
    const name = String(item.name ?? '').replace(/\\/g, '/');
    if (!name || isParentName(name)) continue;
    const isDirectory = item.directory === true;
    const fullName = item.fullName ?? name;
    const path = normalizeDirectoryPath(fullName) || normalizeDirectoryPath(name);
    entries.push({
      name,
      // 目录大小需要递归遍历子文件，列表不再计算；即使旧后端带回了大小也不展示
      size: isDirectory ? '' : String(item.size ?? ''),
      modified: String(item.lastWrite ?? ''),
      type: isDirectory ? '' : String(item.type ?? ''),
      path,
      isDirectory,
      isParent: false,
    });
  }
  return entries;
}

/** 进入子目录或返回上级时使用的“上级目录”行，不依赖后端额外返回的 ../ 项 */
export function createParentEntry(currentPath: string): FileEntry | null {
  const normalized = normalizeDirectoryPath(currentPath);
  if (!normalized) return null;
  return {
    name: '../',
    size: '',
    modified: '',
    type: '',
    path: parentDirectoryPath(normalized),
    isDirectory: true,
    isParent: true,
  };
}

export function rowKeyOf(entry: FileEntry): string {
  if (entry.isParent) return 'parent';
  return `${entry.isDirectory ? 'dir' : 'file'}:${entry.path.toLowerCase()}`;
}

export function canCompress(row: FileEntry): boolean {
  if (row.isDirectory || row.isParent) return false;
  return !NO_COMPRESS_EXTENSIONS.includes(extOf(row.name));
}

export function canDecompress(row: FileEntry): boolean {
  return !row.isDirectory && !row.isParent && ARCHIVE_EXTENSIONS.includes(extOf(row.name));
}

export function formatFileTime(value: string): string {
  const raw = String(value ?? '').trim();
  if (!raw) return '—';
  const date = new Date(raw.includes('T') ? raw : raw.replace(' ', 'T'));
  if (Number.isNaN(date.getTime())) return raw;
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

/** 当前类型筛选：只过滤文件，目录始终保留，便于继续下钻 */
export function filterFileEntries(entries: FileEntry[], kind: FileKindFilterValue): FileEntry[] {
  if (kind === 'all') return entries;
  return entries.filter((entry) => entry.isDirectory || kindOf(entry.name) === kind);
}

/** 筛选条计数：全部=目录+文件，各类型只统计文件，与筛选后的行数口径保持一致 */
export function countFileKinds(entries: FileEntry[]): FileKindCounts {
  const counts = new Map<FileKindKey, number>();
  for (const entry of entries) {
    if (entry.isDirectory) continue;
    const kind = kindOf(entry.name);
    counts.set(kind, (counts.get(kind) ?? 0) + 1);
  }
  return {
    total: entries.length,
    kinds: KIND_ORDER.filter((kind) => (counts.get(kind) ?? 0) > 0).map((kind) => ({
      kind,
      count: counts.get(kind) ?? 0,
    })),
  };
}

export function createDirectoryTree(): DirectoryTreeState {
  return {
    [ROOT_TREE_KEY]: {
      key: ROOT_TREE_KEY,
      path: '',
      label: '/',
      parentKey: null,
      childKeys: [],
      loaded: false,
      loading: false,
    },
  };
}

function sortDirectoryEntries(entries: FileEntry[]): FileEntry[] {
  return entries
    .filter((entry) => entry.isDirectory && !entry.isParent)
    .slice()
    .sort((a, b) =>
      a.name.localeCompare(b.name, undefined, { numeric: true, sensitivity: 'base' }),
    );
}

function pruneUnreachableNodes(state: DirectoryTreeState): DirectoryTreeState {
  const reachable = new Set<string>();
  const pending = [ROOT_TREE_KEY];
  while (pending.length > 0) {
    const key = pending.pop()!;
    if (reachable.has(key)) continue;
    const node = state[key];
    if (!node) continue;
    reachable.add(key);
    pending.push(...node.childKeys);
  }
  const next: DirectoryTreeState = {};
  for (const key of Object.keys(state)) {
    if (reachable.has(key)) next[key] = state[key];
  }
  return next;
}

/**
 * 把某个目录的最新条目合并进目录树，只加载当前展开所需的这一层。
 * 已有子目录的展开内容会被保留；已删除的目录会连同其失效子树一起清理。
 */
export function applyDirectoryEntries(
  state: DirectoryTreeState,
  dirPath: string,
  entries: FileEntry[],
): DirectoryTreeState {
  const normalized = normalizeDirectoryPath(dirPath);
  const key = treeKeyOf(normalized);
  const previous = state[key] ?? {
    key,
    path: normalized,
    label: normalized ? normalized.split('/').pop() || normalized : '/',
    parentKey: normalized ? treeKeyOf(parentDirectoryPath(normalized)) : null,
    childKeys: [],
    loaded: false,
    loading: false,
  };
  const next: DirectoryTreeState = { ...state };
  const childKeys: string[] = [];

  for (const entry of sortDirectoryEntries(entries)) {
    const path = joinDirectoryPath(normalized, entry.name);
    const childKey = treeKeyOf(path);
    if (!childKey || childKeys.includes(childKey)) continue;
    childKeys.push(childKey);
    const existing = next[childKey];
    if (!existing) {
      next[childKey] = {
        key: childKey,
        path,
        label: entry.name,
        parentKey: key,
        childKeys: [],
        loaded: false,
        loading: false,
      };
    } else if (
      existing.parentKey !== key ||
      existing.path !== path ||
      existing.label !== entry.name
    ) {
      next[childKey] = { ...existing, path, label: entry.name, parentKey: key };
    }
  }

  next[key] = { ...previous, childKeys, loaded: true, loading: false };
  return pruneUnreachableNodes(next);
}

export function setTreeNodeLoading(
  state: DirectoryTreeState,
  path: string,
  loading: boolean,
): DirectoryTreeState {
  const key = treeKeyOf(path);
  const node = state[key];
  if (!node || node.loading === loading) return state;
  return { ...state, [key]: { ...node, loading } };
}

/** 只展开当前 expandedKeys 可见的节点，大目录不会把未展开的整棵树都渲染出来 */
export function flattenDirectoryTree(
  state: DirectoryTreeState,
  expandedKeys: ReadonlySet<string>,
): DirectoryTreeRow[] {
  const rows: DirectoryTreeRow[] = [];
  const visit = (key: string, depth: number) => {
    const node = state[key];
    if (!node) return;
    const expanded = expandedKeys.has(key);
    const hasChildren =
      node.loading || node.childKeys.length > 0 || (!node.loaded && key !== ROOT_TREE_KEY);
    rows.push({ ...node, depth, expanded, hasChildren });
    if (!expanded) return;
    for (const childKey of node.childKeys) visit(childKey, depth + 1);
  };
  visit(ROOT_TREE_KEY, 0);
  return rows;
}
