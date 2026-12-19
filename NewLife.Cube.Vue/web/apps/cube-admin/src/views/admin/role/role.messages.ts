/**
 * 角色权限页本页新增文案（不改共享词表）。
 *
 * 只登记 zh-CN / zh-TW / en-US；其余语言由 vue-i18n 按 en-US 回退。
 * 在模块加载时合并到全局 i18n，同一实例只登记一次。
 */
import i18n from '@newlifex/cube-vue/core/i18n';

type RoleLocale = 'zh-CN' | 'zh-TW' | 'en-US';

export const roleMessages: Record<RoleLocale, Record<string, string>> = {
  'zh-CN': {
    'rolePage.kicker': '访问控制',
    'rolePage.title': '角色与权限',
    'rolePage.subtitle': '用角色组织权限，成员只看到被授权的功能与数据。',
    'rolePage.help': '权限说明',
    'rolePage.helpTitle': '权限说明',
    'rolePage.helpIntro': '每个角色由「功能权限」与「数据范围」共同决定成员能看到什么、能做什么。',
    'rolePage.helpFeature':
      '功能权限：在权限矩阵中按菜单勾选权限位。标准位包括查看、新增、修改、删除，具体以菜单实际下发的权限位为准。',
    'rolePage.helpScope': '数据范围：在「编辑角色」中维护，决定该角色能查看哪些业务数据。',
    'rolePage.helpSave': '保存后立即对该角色成员生效；租户管理员只能授予自己拥有的权限。',
    'rolePage.searchPlaceholder': '搜索角色',
    'rolePage.roleListLabel': '角色列表',
    'rolePage.saveHint': '修改后保存生效',
    'rolePage.empty': '当前条件下没有匹配的角色',
    'rolePage.selectHint': '从左侧选择角色查看权限矩阵',
    'rolePage.noRemark': '暂无角色说明',
    'rolePage.roleCount': '{count} 个',
    'rolePage.permissionSummary': '已选功能权限 {granted} / {total}',
    'rolePage.permissionHint': '未勾选的菜单不会出现在该角色成员的导航中',
    'rolePage.module': '功能模块',
    'rolePage.branchGrant': '整组授权',
    'rolePage.collapse': '收起子菜单',
    'rolePage.expand': '展开子菜单',
    'rolePage.emptyMatrix': '没有可配置的菜单权限',
    'rolePage.dataScope': '数据范围',
    'rolePage.dataScopeHint': '决定该角色能查看哪些业务数据',
    'rolePage.dataScopeReadonly': '数据范围由「编辑角色」表单维护',
    'rolePage.dataScopeGroup': '数据范围',
    'rolePage.scope.0': '全部数据',
    'rolePage.scope.1': '本部门及以下',
    'rolePage.scope.2': '本部门',
    'rolePage.scope.3': '仅本人',
    'rolePage.scope.4': '自定义',
    'rolePage.dirty': '有未保存的修改',
    'rolePage.saved': '已保存',
    'rolePage.restore': '恢复修改',
    'rolePage.savePermission': '保存权限',
    'rolePage.footNote': '保存后立即对该角色成员生效',
    'rolePage.disabled': '已停用',
    'rolePage.type.ordinary': '普通角色',
    'rolePage.type.tenant': '租户角色',
    'rolePage.more': '更多操作',
    'rolePage.deleteRole': '删除角色',
  },
  'zh-TW': {
    'rolePage.kicker': '存取控制',
    'rolePage.title': '角色與權限',
    'rolePage.subtitle': '用角色組織權限，成員只看到被授權的功能與資料。',
    'rolePage.help': '權限說明',
    'rolePage.helpTitle': '權限說明',
    'rolePage.helpIntro': '每個角色由「功能權限」與「資料範圍」共同決定成員能看到什麼、能做什麼。',
    'rolePage.helpFeature':
      '功能權限：在權限矩陣中按選單勾選權限位。標準位包括檢視、新增、修改、刪除，實際以選單下發的權限位為準。',
    'rolePage.helpScope': '資料範圍：在「編輯角色」中維護，決定該角色能查看哪些業務資料。',
    'rolePage.helpSave': '儲存後立即對該角色成員生效；租戶管理員只能授予自己擁有的權限。',
    'rolePage.searchPlaceholder': '搜尋角色',
    'rolePage.roleListLabel': '角色列表',
    'rolePage.saveHint': '修改後儲存生效',
    'rolePage.empty': '目前條件下沒有符合的角色',
    'rolePage.selectHint': '從左側選擇角色查看權限矩陣',
    'rolePage.noRemark': '尚無角色說明',
    'rolePage.roleCount': '{count} 個',
    'rolePage.permissionSummary': '已選功能權限 {granted} / {total}',
    'rolePage.permissionHint': '未勾選的選單不會出現在該角色成員的導覽中',
    'rolePage.module': '功能模組',
    'rolePage.branchGrant': '整組授權',
    'rolePage.collapse': '收合子選單',
    'rolePage.expand': '展開子選單',
    'rolePage.emptyMatrix': '沒有可設定的選單權限',
    'rolePage.dataScope': '資料範圍',
    'rolePage.dataScopeHint': '決定該角色能查看哪些業務資料',
    'rolePage.dataScopeReadonly': '資料範圍由「編輯角色」表單維護',
    'rolePage.dataScopeGroup': '資料範圍',
    'rolePage.scope.0': '全部資料',
    'rolePage.scope.1': '本部門及以下',
    'rolePage.scope.2': '本部門',
    'rolePage.scope.3': '僅本人',
    'rolePage.scope.4': '自訂',
    'rolePage.dirty': '有未儲存的修改',
    'rolePage.saved': '已儲存',
    'rolePage.restore': '還原修改',
    'rolePage.savePermission': '儲存權限',
    'rolePage.footNote': '儲存後立即對該角色成員生效',
    'rolePage.disabled': '已停用',
    'rolePage.type.ordinary': '一般角色',
    'rolePage.type.tenant': '租戶角色',
    'rolePage.more': '更多操作',
    'rolePage.deleteRole': '刪除角色',
  },
  'en-US': {
    'rolePage.kicker': 'Access control',
    'rolePage.title': 'Roles & permissions',
    'rolePage.subtitle': 'Organize access by role so members see only the features and data they are granted.',
    'rolePage.help': 'Permission guide',
    'rolePage.helpTitle': 'Permission guide',
    'rolePage.helpIntro':
      'A role combines feature permissions with a data scope to decide what its members can see and do.',
    'rolePage.helpFeature':
      'Feature permissions: tick permission bits per menu in the matrix. Standard bits include view, create, update and delete; the exact set comes from each menu.',
    'rolePage.helpScope':
      'Data scope: maintained in the “Edit role” form and decides which business data the role can view.',
    'rolePage.helpSave':
      'Changes take effect for role members immediately after saving. Tenant administrators can grant only permissions they own.',
    'rolePage.searchPlaceholder': 'Search roles',
    'rolePage.roleListLabel': 'Role list',
    'rolePage.saveHint': 'Save changes to apply',
    'rolePage.empty': 'No roles match the current filters',
    'rolePage.selectHint': 'Select a role on the left to view its permission matrix',
    'rolePage.noRemark': 'No description for this role',
    'rolePage.roleCount': '{count} roles',
    'rolePage.permissionSummary': 'Selected permissions {granted} / {total}',
    'rolePage.permissionHint': 'Unchecked menus are hidden from the navigation of this role’s members',
    'rolePage.module': 'Module',
    'rolePage.branchGrant': 'Grant group',
    'rolePage.collapse': 'Collapse children',
    'rolePage.expand': 'Expand children',
    'rolePage.emptyMatrix': 'No menu permissions to configure',
    'rolePage.dataScope': 'Data scope',
    'rolePage.dataScopeHint': 'Decides which business data this role can view',
    'rolePage.dataScopeReadonly': 'Data scope is maintained in the “Edit role” form',
    'rolePage.dataScopeGroup': 'Data scope',
    'rolePage.scope.0': 'All data',
    'rolePage.scope.1': 'This department and below',
    'rolePage.scope.2': 'This department',
    'rolePage.scope.3': 'Own data only',
    'rolePage.scope.4': 'Custom',
    'rolePage.dirty': 'Unsaved changes',
    'rolePage.saved': 'Saved',
    'rolePage.restore': 'Discard changes',
    'rolePage.savePermission': 'Save permissions',
    'rolePage.footNote': 'Applies to members of this role immediately after saving',
    'rolePage.disabled': 'Disabled',
    'rolePage.type.ordinary': 'Standard role',
    'rolePage.type.tenant': 'Tenant role',
    'rolePage.more': 'More actions',
    'rolePage.deleteRole': 'Delete role',
  },
};

let installedOn: object | null = null;

/** 把角色页文案合并到全局 i18n；同一实例重复调用不会重复注册。 */
export function installRoleMessages(): void {
  if (installedOn === i18n) return;
  installedOn = i18n;
  for (const [locale, messages] of Object.entries(roleMessages)) {
    i18n.global.mergeLocaleMessage(locale as RoleLocale, messages);
  }
}
