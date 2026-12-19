/**
 * 状态页（登录失效 / 无权限 / 404 / 加载）本页新增文案。
 *
 * 只登记 zh-CN / zh-TW / en-US；其余语言由 vue-i18n 按 en-US 回退。
 * 在模块加载时合并到全局 i18n，同一实例只登记一次。
 */
import i18n from '@newlifex/cube-vue/core/i18n';

type StatusLocale = 'zh-CN' | 'zh-TW' | 'en-US';

export const statusMessages: Record<StatusLocale, Record<string, string>> = {
  'zh-CN': {
    'statusPage.unauthorized.kicker': '登录状态',
    'statusPage.unauthorized.redirectHint': '重新登录后会回到刚才访问的页面。',
    'statusPage.forbidden.kicker': '权限不足',
    'statusPage.forbidden.title': '你没有访问这个页面的权限',
    'statusPage.forbidden.desc': '当前账号缺少访问该页面的权限。可以联系管理员申请开通，或返回工作台继续处理其它事项。',
    'statusPage.forbidden.requiredPermission': '所需权限',
    'statusPage.notFound.kicker': '页面不存在',
    'statusPage.notFound.title': '页面走丢了',
    'statusPage.notFound.desc': '你访问的地址不存在，或对应的菜单已被移除。请检查链接，也可以从左侧菜单重新进入。',
    'statusPage.backWorkbench': '返回工作台',
    'statusPage.backPrevious': '返回上一页',
    'statusPage.errorCode': '错误编号',
    'statusPage.copied': '已复制错误编号',
    'statusPage.copyFailed': '复制失败，请手动复制',
    'statusPage.loading.kicker': '加载中',
    'statusPage.loading.title': '正在整理数据',
    'statusPage.loading.desc': '首次打开使用骨架屏，避免页面跳动；翻页、筛选等局部更新只显示轻量加载，不会让整页闪一下。',
    'statusPage.loading.tip': '正在加载，请稍候',
  },
  'zh-TW': {
    'statusPage.unauthorized.kicker': '登入狀態',
    'statusPage.unauthorized.redirectHint': '重新登入後會回到剛才造訪的頁面。',
    'statusPage.forbidden.kicker': '權限不足',
    'statusPage.forbidden.title': '你沒有存取這個頁面的權限',
    'statusPage.forbidden.desc': '目前帳號缺少存取該頁面的權限。可以聯絡管理員申請開通，或返回工作台繼續處理其他事項。',
    'statusPage.forbidden.requiredPermission': '所需權限',
    'statusPage.notFound.kicker': '頁面不存在',
    'statusPage.notFound.title': '頁面走丟了',
    'statusPage.notFound.desc': '你造訪的網址不存在，或對應的選單已被移除。請檢查連結，也可以從左側選單重新進入。',
    'statusPage.backWorkbench': '返回工作台',
    'statusPage.backPrevious': '返回上一頁',
    'statusPage.errorCode': '錯誤編號',
    'statusPage.copied': '已複製錯誤編號',
    'statusPage.copyFailed': '複製失敗，請手動複製',
    'statusPage.loading.kicker': '載入中',
    'statusPage.loading.title': '正在整理資料',
    'statusPage.loading.desc': '首次開啟使用骨架屏，避免頁面跳動；翻頁、篩選等局部更新只顯示輕量載入，不會讓整頁閃一下。',
    'statusPage.loading.tip': '正在載入，請稍候',
  },
  'en-US': {
    'statusPage.unauthorized.kicker': 'Sign-in status',
    'statusPage.unauthorized.redirectHint': 'After signing in again, you will return to the page you were trying to open.',
    'statusPage.forbidden.kicker': 'Access denied',
    'statusPage.forbidden.title': 'You do not have access to this page',
    'statusPage.forbidden.desc':
      'Your account is missing the permission required for this page. Ask an administrator for access, or return to the workbench to continue elsewhere.',
    'statusPage.forbidden.requiredPermission': 'Required permission',
    'statusPage.notFound.kicker': 'Page not found',
    'statusPage.notFound.title': 'This page took a wrong turn',
    'statusPage.notFound.desc':
      'The address does not exist, or its menu entry has been removed. Check the link or reopen the page from the sidebar.',
    'statusPage.backWorkbench': 'Back to workbench',
    'statusPage.backPrevious': 'Go back',
    'statusPage.errorCode': 'Error reference',
    'statusPage.copied': 'Error reference copied',
    'statusPage.copyFailed': 'Copy failed — please copy it manually',
    'statusPage.loading.kicker': 'Loading',
    'statusPage.loading.title': 'Loading your data',
    'statusPage.loading.desc':
      'The first load uses a skeleton to prevent layout jumps; later updates keep the page in place with a lightweight indicator.',
    'statusPage.loading.tip': 'Loading, please wait',
  },
};

let installedOn: object | null = null;

/** 把状态页文案合并到全局 i18n；同一实例重复调用不会重复注册。 */
export function installStatusMessages(): void {
  if (installedOn === i18n) return;
  installedOn = i18n;
  for (const [locale, messages] of Object.entries(statusMessages)) {
    i18n.global.mergeLocaleMessage(locale as StatusLocale, messages);
  }
}
