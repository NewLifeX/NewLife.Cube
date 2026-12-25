/**
 * 用户列表的名称列直达用户详情页。
 *
 * 当前皮肤遵循 `/meta` 驱动，不在列表页手写列清单；这里仅用 page preset 为现有
 * `/Admin/User` 列表的 `Name` / `DisplayName` 列补上链接模板，让管理员点击用户名即可进入带 UserNav
 * 的用户详情；权限与目标用户范围仍由后端数据权限校验。
 */
import { getConfig } from '../configure';
import { registerPagePreset } from '../engine/pagePreset';
import { normalizeMenuUrl } from '../utils/url';

/**
 * 注册用户列表的详情链接。
 *
 * 按当前路由命名风格生成详情地址，支持用 `{Id}` 模板替换行主键。
 */
export function registerUserDetailLinkPreset(): void {
  const style = getConfig().router?.routeNamingStyle === 'kebab' ? 'kebab' : 'pascal';
  const detailPath = normalizeMenuUrl('/Admin/User/Detail', style);
  registerPagePreset('/Admin/User', {
    list: {
      patch: {
        Name: {
          url: `${detailPath}?Id={Id}`,
          target: '_self',
        },
        DisplayName: {
          url: `${detailPath}?Id={Id}`,
          target: '_self',
        },
      },
    },
  });
}
