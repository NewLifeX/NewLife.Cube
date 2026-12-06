/** 个人数据导出地址。只下载当前登录用户，后端拒绝代下别人的数据 */
export const PERSONAL_DATA_URL = '/Admin/User/ExportData';

/**
 * 拉取个人数据文件并触发浏览器下载。
 * 请求使用 blob，不把令牌写进地址。
 */
export async function downloadPersonalData(
  get: (url: string, config?: Record<string, unknown>) => Promise<unknown>,
  filename = 'personal-data.json',
): Promise<void> {
  const res = await get(PERSONAL_DATA_URL, { responseType: 'blob' });
  const blob = res instanceof Blob ? res : null;
  if (!blob || blob.size === 0) throw new Error('empty export');

  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}
