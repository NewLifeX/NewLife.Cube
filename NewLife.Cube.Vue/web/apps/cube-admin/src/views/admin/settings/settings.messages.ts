/**
 * 设置中心本页新增文案（不改共享词表）。
 *
 * 只登记 zh-CN / zh-TW / en-US；其余语言由 vue-i18n 按 en-US 回退。
 * 在模块加载时合并到全局 i18n，同一实例只登记一次，重复进入页面不会重复注册。
 */
import i18n from '@newlifex/cube-vue/core/i18n';

type SettingsLocale = 'zh-CN' | 'zh-TW' | 'en-US';

export const settingsMessages: Record<SettingsLocale, Record<string, string>> = {
  'zh-CN': {
    'settingsPage.kicker': '系统配置',
    'settingsPage.subtitle':
      '站点级配置：品牌与登录页保存后对所有成员生效；表单打开方式当前仅保存在本浏览器。主题、明暗和密度由成员保存在各自浏览器。',
    'settingsPage.saveSettings': '保存设置',
    'settingsPage.restore': '恢复上次保存',
    'settingsPage.saved': '已保存',
    'settingsPage.dirty': '有未保存的修改',
    'settingsPage.saving': '保存中…',
    'settingsPage.navLabel': '设置分类',
    'settingsPage.panel.Cube': '站点外观',
    'settingsPage.hint.Core': '基础运行参数与站点信息',
    'settingsPage.hint.Sys': '系统级运行设置',
    'settingsPage.hint.Star': '星尘框架相关设置',
    'settingsPage.hint.XCode': '数据中间件与连接设置',
    'settingsPage.hint.Cube': '站点品牌、表单打开方式与登录设置',
    'settingsPage.hint.Vue': 'Vue 皮肤专属的登录页与品牌展示',
    'settingsPage.hint.SmsConfig': '短信服务与发送配置',
    'settingsPage.hint.MailConfig': '邮件服务与发送配置',
    'settingsPage.hint.OAuthConfig': '第三方登录与授权配置',
    'settingsPage.surface.title': '表单打开方式',
    'settingsPage.surface.desc':
      '新增、编辑等操作统一使用同一种呈现方式，避免同一个站点里两种方式混用。',
    'settingsPage.surface.groupLabel': '表单打开方式',
    'settingsPage.surface.drawer': '右侧抽屉',
    'settingsPage.surface.drawerDesc':
      '保留列表上下文，适合需要对照数据、连续处理多条记录的管理场景。',
    'settingsPage.surface.modal': '居中弹窗',
    'settingsPage.surface.modalDesc': '聚焦当前表单，适合字段较少、一次只需完成一件事的场景。',
    'settingsPage.surface.recommended': '推荐',
    'settingsPage.surface.note':
      '轻量确认、删除二次确认仍使用确认框，不受此设置影响；手机端两种方式都会适配为单栏全屏。',
    'settingsPage.surface.localOnly': '当前版本仅保存到本浏览器，尚未接入服务端全员同步。',
    'settingsPage.surface.pending': '草稿已修改，保存后生效',
    'settingsPage.surface.effectiveNow': '当前生效：{name}',
  },
  'zh-TW': {
    'settingsPage.kicker': '系統設定',
    'settingsPage.subtitle':
      '站點級設定：品牌與登入頁儲存後對所有成員生效；表單開啟方式目前僅儲存在本瀏覽器。主題、明暗與密度由成員儲存在各自瀏覽器。',
    'settingsPage.saveSettings': '儲存設定',
    'settingsPage.restore': '還原上次儲存',
    'settingsPage.saved': '已儲存',
    'settingsPage.dirty': '有未儲存的修改',
    'settingsPage.saving': '儲存中…',
    'settingsPage.navLabel': '設定分類',
    'settingsPage.panel.Cube': '站點外觀',
    'settingsPage.hint.Core': '基礎執行參數與站點資訊',
    'settingsPage.hint.Sys': '系統級執行設定',
    'settingsPage.hint.Star': '星塵框架相關設定',
    'settingsPage.hint.XCode': '資料中間件與連線設定',
    'settingsPage.hint.Cube': '站點品牌、表單開啟方式與登入設定',
    'settingsPage.hint.Vue': 'Vue 皮膚專屬的登入頁與品牌展示',
    'settingsPage.hint.SmsConfig': '簡訊服務與傳送設定',
    'settingsPage.hint.MailConfig': '郵件服務與傳送設定',
    'settingsPage.hint.OAuthConfig': '第三方登入與授權設定',
    'settingsPage.surface.title': '表單開啟方式',
    'settingsPage.surface.desc': '新增、編輯等操作統一使用同一種呈現方式，避免同一個站點裡兩種方式混用。',
    'settingsPage.surface.groupLabel': '表單開啟方式',
    'settingsPage.surface.drawer': '右側抽屜',
    'settingsPage.surface.drawerDesc': '保留列表上下脈絡，適合需要對照資料、連續處理多筆記錄的管理場景。',
    'settingsPage.surface.modal': '置中彈窗',
    'settingsPage.surface.modalDesc': '聚焦目前表單，適合欄位較少、一次只需完成一件事的場景。',
    'settingsPage.surface.recommended': '推薦',
    'settingsPage.surface.note':
      '輕量確認、刪除二次確認仍使用確認框，不受此設定影響；手機端兩種方式都會適配為單欄全螢幕。',
    'settingsPage.surface.localOnly': '目前版本僅儲存到本瀏覽器，尚未接入伺服器端全員同步。',
    'settingsPage.surface.pending': '草稿已修改，儲存後生效',
    'settingsPage.surface.effectiveNow': '目前生效：{name}',
  },
  'en-US': {
    'settingsPage.kicker': 'System configuration',
    'settingsPage.subtitle':
      'Site-level settings for branding and sign-in apply to all members after saving; form display is stored only in this browser for now. Theme, brightness and density stay in each member’s browser.',
    'settingsPage.saveSettings': 'Save settings',
    'settingsPage.restore': 'Restore saved',
    'settingsPage.saved': 'Saved',
    'settingsPage.dirty': 'Unsaved changes',
    'settingsPage.saving': 'Saving…',
    'settingsPage.navLabel': 'Settings categories',
    'settingsPage.panel.Cube': 'Site appearance',
    'settingsPage.hint.Core': 'Basic runtime options and site details',
    'settingsPage.hint.Sys': 'System-level runtime options',
    'settingsPage.hint.Star': 'Stardust framework options',
    'settingsPage.hint.XCode': 'Data middleware and connection options',
    'settingsPage.hint.Cube': 'Site branding, form display and sign-in options',
    'settingsPage.hint.Vue': 'Vue skin sign-in page and branding options',
    'settingsPage.hint.SmsConfig': 'SMS provider and delivery settings',
    'settingsPage.hint.MailConfig': 'Mail provider and delivery settings',
    'settingsPage.hint.OAuthConfig': 'Third-party sign-in and authorization settings',
    'settingsPage.surface.title': 'Form display',
    'settingsPage.surface.desc':
      'Create and edit forms use one consistent presentation across the site instead of mixing two patterns.',
    'settingsPage.surface.groupLabel': 'Form display',
    'settingsPage.surface.drawer': 'Right-side drawer',
    'settingsPage.surface.drawerDesc':
      'Keeps the list in view — best when comparing records or handling several entries in a row.',
    'settingsPage.surface.modal': 'Centered dialog',
    'settingsPage.surface.modalDesc':
      'Focuses on a single form — best for short forms and one task at a time.',
    'settingsPage.surface.recommended': 'Recommended',
    'settingsPage.surface.note':
      'Lightweight confirmations and delete confirmations keep using dialogs. Both patterns become a single full-screen column on mobile.',
    'settingsPage.surface.localOnly':
      'This version only stores the choice in this browser; server-side rollout to all members is not connected yet.',
    'settingsPage.surface.pending': 'Draft changed — save to apply',
    'settingsPage.surface.effectiveNow': 'In effect: {name}',
  },
};

let installedOn: object | null = null;

/** 把设置页文案合并到全局 i18n；同一实例重复调用不会重复注册。 */
export function installSettingsMessages(): void {
  if (installedOn === i18n) return;
  installedOn = i18n;
  for (const [locale, messages] of Object.entries(settingsMessages)) {
    i18n.global.mergeLocaleMessage(locale as SettingsLocale, messages);
  }
}
