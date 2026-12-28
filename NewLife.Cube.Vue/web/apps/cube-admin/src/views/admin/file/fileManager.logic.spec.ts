import { describe, expect, it } from 'vitest';
import {
  ROOT_TREE_KEY,
  applyDirectoryEntries,
  buildBreadcrumbs,
  canCompress,
  canDecompress,
  countFileKinds,
  createDirectoryTree,
  createParentEntry,
  directoryTrail,
  filterFileEntries,
  flattenDirectoryTree,
  formatFileTime,
  joinDirectoryPath,
  kindOf,
  normalizeDirectoryPath,
  normalizeFileEntries,
  parentDirectoryPath,
  rowKeyOf,
  treeKeyOf,
  type DirectoryTreeState,
  type FileEntry,
} from './fileManager.logic';

function entry(name: string, isDirectory = false, path = name): FileEntry {
  return {
    name,
    size: isDirectory ? '' : '1.00K',
    modified: '2026-12-28 10:00:00',
    type: isDirectory ? '' : name.split('.').pop()?.toUpperCase() || '',
    path,
    isDirectory,
    isParent: false,
  };
}

describe('fileManager.logic 目录与列表转换', () => {
  it('应该统一解析业务体与裸数组响应，并把目录大小置空、过滤 ../', () => {
    const response = {
      code: 0,
      data: [
        {
          name: '../',
          fullName: '',
          directory: true,
          size: null,
          lastWrite: '0001-01-01 00:00:00',
          type: null,
        },
        {
          name: 'docs',
          fullName: 'docs',
          directory: true,
          size: '1.25G',
          lastWrite: '2026-12-28 10:00:00',
          type: null,
        },
        {
          name: 'Guide.MD',
          fullName: 'docs\\Guide.MD',
          directory: false,
          size: '2.00K',
          lastWrite: '2026-12-28 11:00:00',
          type: 'MD',
        },
      ],
    };

    const entries = normalizeFileEntries(response);
    expect(entries).toHaveLength(2);
    expect(entries[0]).toMatchObject({
      name: 'docs',
      path: 'docs',
      isDirectory: true,
      size: '',
      type: '',
      isParent: false,
    });
    expect(entries[1]).toMatchObject({
      name: 'Guide.MD',
      path: 'docs/Guide.MD',
      isDirectory: false,
      size: '2.00K',
      type: 'MD',
    });
    expect(normalizeFileEntries([])).toEqual([]);
    expect(normalizeFileEntries({ data: 'invalid' })).toEqual([]);
  });

  it('应该规范化相对路径，并正确处理根目录与上级目录', () => {
    expect(normalizeDirectoryPath('\\Docs\\Sub//')).toBe('Docs/Sub');
    expect(normalizeDirectoryPath('/.tmp/./nested/')).toBe('.tmp/nested');
    expect(normalizeDirectoryPath(undefined)).toBe('');
    expect(joinDirectoryPath('', 'Alpha')).toBe('Alpha');
    expect(joinDirectoryPath('Alpha', 'Beta')).toBe('Alpha/Beta');
    expect(parentDirectoryPath('Alpha/Beta')).toBe('Alpha');
    expect(parentDirectoryPath('Alpha')).toBe('');
    expect(parentDirectoryPath('')).toBe('');
    expect(directoryTrail('Alpha/Beta')).toEqual(['', 'Alpha', 'Alpha/Beta']);
    expect(directoryTrail('')).toEqual(['']);
    expect(buildBreadcrumbs('Alpha/Beta')).toEqual([
      { path: '', label: '/' },
      { path: 'Alpha', label: 'Alpha' },
      { path: 'Alpha/Beta', label: 'Beta' },
    ]);
    expect(buildBreadcrumbs('Alpha/Beta', '目录')[0]).toEqual({ path: '', label: '目录' });
    expect(createParentEntry('')).toBeNull();
    expect(createParentEntry('Alpha/Beta')).toMatchObject({
      path: 'Alpha',
      isDirectory: true,
      isParent: true,
    });
  });

  it('应该按扩展名给文件分类，并阻止目录出现压缩/解压动作', () => {
    expect(kindOf('photo.PNG')).toBe('image');
    expect(kindOf('bundle.tar')).toBe('archive');
    expect(kindOf('readme.md')).toBe('document');
    expect(kindOf('movie.mp4')).toBe('media');
    expect(kindOf('main.ts')).toBe('code');
    expect(kindOf('unknown.bin')).toBe('other');

    expect(canCompress(entry('docs', true))).toBe(false);
    expect(canCompress(entry('archive.zip'))).toBe(false);
    expect(canCompress(entry('database.db'))).toBe(false);
    expect(canCompress(entry('notes.txt'))).toBe(true);
    expect(canDecompress(entry('archive.tar'))).toBe(true);
    expect(canDecompress(entry('docs', true))).toBe(false);
    expect(canDecompress(entry('notes.txt'))).toBe(false);
  });

  it('应该让“全部”统计目录与文件，类型计数只统计文件，筛选时目录始终保留', () => {
    const entries = [
      entry('Alpha', true),
      entry('photo.png'),
      entry('readme.md'),
      entry('main.ts'),
      entry('other.bin'),
    ];

    expect(countFileKinds(entries)).toEqual({
      total: 5,
      kinds: [
        { kind: 'image', count: 1 },
        { kind: 'document', count: 1 },
        { kind: 'code', count: 1 },
        { kind: 'other', count: 1 },
      ],
    });
    expect(filterFileEntries(entries, 'all')).toBe(entries);
    expect(filterFileEntries(entries, 'document').map((item) => item.name)).toEqual([
      'Alpha',
      'readme.md',
    ]);
    expect(filterFileEntries(entries, 'media').map((item) => item.name)).toEqual(['Alpha']);
    expect(
      filterFileEntries(
        entries.filter((item) => !item.isDirectory),
        'media',
      ),
    ).toEqual([]);

    const keys = entries.map(rowKeyOf);
    expect(new Set(keys).size).toBe(entries.length);
    expect(rowKeyOf({ ...entry('Alpha', true), isParent: true })).toBe('parent');
  });

  it('应该按时间显示到分钟，无法解析的时间保持原样', () => {
    expect(formatFileTime('2026-12-28 10:05:30')).toBe('2026-12-28 10:05');
    expect(formatFileTime('not-a-date')).toBe('not-a-date');
    expect(formatFileTime('')).toBe('—');
  });
});

describe('fileManager.logic 懒加载目录树', () => {
  function applyRoot(state: DirectoryTreeState, names: string[]): DirectoryTreeState {
    return applyDirectoryEntries(
      state,
      '',
      names.map((name) => entry(name, true)),
    );
  }

  it('应该在根列表返回后建立根节点与第一层目录，不把文件放入目录树', () => {
    const initial = createDirectoryTree();
    expect(Object.keys(initial)).toEqual([ROOT_TREE_KEY]);
    expect(initial[ROOT_TREE_KEY]).toMatchObject({ loaded: false, loading: false, childKeys: [] });

    const state = applyDirectoryEntries(initial, '', [
      entry('Beta', true),
      entry('Alpha', true),
      entry('readme.md'),
    ]);
    expect(state[ROOT_TREE_KEY]).toMatchObject({
      loaded: true,
      childKeys: [treeKeyOf('Alpha'), treeKeyOf('Beta')],
    });

    const expanded = new Set<string>([ROOT_TREE_KEY]);
    expect(
      flattenDirectoryTree(state, expanded).map((node) => [node.label, node.depth, node.expanded]),
    ).toEqual([
      ['/', 0, true],
      ['Alpha', 1, false],
      ['Beta', 1, false],
    ]);

    const collapsed = flattenDirectoryTree(state, new Set());
    expect(collapsed.map((node) => node.label)).toEqual(['/']);
  });

  it('应该只在展开目录时合并该层子目录，并保留其他分支的状态', () => {
    let state = applyRoot(createDirectoryTree(), ['Alpha', 'Beta']);
    state = applyDirectoryEntries(state, 'Alpha', [entry('Nested', true), entry('Alpha.txt')]);

    const expanded = new Set<string>([ROOT_TREE_KEY, treeKeyOf('Alpha')]);
    expect(flattenDirectoryTree(state, expanded).map((node) => [node.label, node.depth])).toEqual([
      ['/', 0],
      ['Alpha', 1],
      ['Nested', 2],
      ['Beta', 1],
    ]);

    // 重新加载根目录时保留 Alpha 已加载的子节点
    state = applyRoot(state, ['Alpha', 'Gamma']);
    expect(state[treeKeyOf('Alpha/Nested')]).toBeDefined();
    expect(state[treeKeyOf('Beta')]).toBeUndefined();
    expect(state[ROOT_TREE_KEY].childKeys).toEqual([treeKeyOf('Alpha'), treeKeyOf('Gamma')]);
  });

  it('应该只在目录未加载时显示可展开箭头，并支持先展开后加载子节点', () => {
    let state = applyRoot(createDirectoryTree(), ['Alpha', 'Empty']);
    const expanded = new Set<string>([ROOT_TREE_KEY, treeKeyOf('Alpha')]);

    const beforeLoad = flattenDirectoryTree(state, expanded);
    expect(beforeLoad.find((node) => node.label === 'Alpha')).toMatchObject({
      expanded: true,
      hasChildren: true,
      loaded: false,
    });
    expect(beforeLoad.map((node) => node.label)).toEqual(['/', 'Alpha', 'Empty']);

    state = applyDirectoryEntries(state, 'Alpha', [entry('Nested', true)]);
    state = applyDirectoryEntries(state, 'Empty', []);
    const afterLoad = flattenDirectoryTree(state, expanded);
    expect(afterLoad.map((node) => node.label)).toEqual(['/', 'Alpha', 'Nested', 'Empty']);
    expect(afterLoad.find((node) => node.label === 'Empty')?.hasChildren).toBe(false);
  });

  it('应该对路径大小写去重，并清理已不存在的目录子树', () => {
    let state = applyRoot(createDirectoryTree(), ['Alpha', 'Beta']);
    state = applyDirectoryEntries(state, 'Alpha', [entry('Nested', true)]);
    state = applyRoot(state, ['alpha']);
    // 仅大小写变化的同一目录保留其已加载的子节点
    expect(Object.keys(state).sort()).toEqual(
      [ROOT_TREE_KEY, treeKeyOf('Alpha'), treeKeyOf('Alpha/Nested')].sort(),
    );
    expect(state[ROOT_TREE_KEY].childKeys).toEqual([treeKeyOf('alpha')]);
    // 目录被删除时连同其整棵子树一并清理
    state = applyRoot(state, []);
    expect(Object.keys(state)).toEqual([ROOT_TREE_KEY]);

    const path = directoryTrail('Alpha/Nested');
    expect(path.map(treeKeyOf)).toEqual([
      ROOT_TREE_KEY,
      treeKeyOf('Alpha'),
      treeKeyOf('Alpha/Nested'),
    ]);
  });
});
