import { createI18n } from 'vue-i18n';
import zhCN from './locales/zh-CN';
import zhTW from './locales/zh-TW';
import enUS from './locales/en-US';
import esES from './locales/es';
import deDE from './locales/de';
import jaJP from './locales/ja';
import frFR from './locales/fr';
import ptBR from './locales/pt';
import ruRU from './locales/ru';
import koKR from './locales/ko';
import arSA from './locales/ar';
/* Element Plus 组件（含 ElMessageBox / ElPagination 等）默认英文文案，
   必须显式传入与框架 i18n 一致的 locale 才会显示「确定 / 取消」 */
import epZhCn from 'element-plus/es/locale/lang/zh-cn';
import epZhTw from 'element-plus/es/locale/lang/zh-tw';
import epEnUs from 'element-plus/es/locale/lang/en';
import epEs from 'element-plus/es/locale/lang/es';
import epDe from 'element-plus/es/locale/lang/de';
import epJa from 'element-plus/es/locale/lang/ja';
import epFr from 'element-plus/es/locale/lang/fr';
import epPt from 'element-plus/es/locale/lang/pt';
import epRu from 'element-plus/es/locale/lang/ru';
import epKo from 'element-plus/es/locale/lang/ko';
import epAr from 'element-plus/es/locale/lang/ar';
import { USER_NAV_MESSAGES } from './userNav';

/** 支持的语言。前三位固定为简体中文、繁體中文、英文，其余与 README 语种顺序一致 */
export const supportedLanguages = [
  { label: '中文', value: 'zh-CN' },
  { label: '繁體中文', value: 'zh-TW' },
  { label: 'English', value: 'en-US' },
  { label: 'Español', value: 'es-ES' },
  { label: 'Deutsch', value: 'de-DE' },
  { label: '日本語', value: 'ja-JP' },
  { label: 'Français', value: 'fr-FR' },
  { label: 'Português', value: 'pt-BR' },
  { label: 'Русский', value: 'ru-RU' },
  { label: '한국어', value: 'ko-KR' },
  { label: 'العربية', value: 'ar-SA' },
] as const;

export type CubeLocale = (typeof supportedLanguages)[number]['value'];

const supportedValues = supportedLanguages.map((item) => item.value) as readonly string[];

/** 站点下发的语言设置（`/Cube/Site` 的 language 字段） */
export interface SiteLanguageInput {
  /** 当前请求解析出的语言 */
  current?: string | null;
  /** 站点默认语言 */
  default?: string | null;
  /** 是否锁定语言 */
  locked?: boolean;
  /** 站点支持的语言 */
  options?: ReadonlyArray<{ name?: string | null }> | null;
}

/**
 * 将语言代码归一化到前端已实现的区域语言
 *
 * 裸语言码（en）与未收录区域（de-AT）按前缀映射，中文按书写系统区分繁简；
 * 完全不支持的语言返回 null，由调用方决定回退。
 * @param value 原始语言代码
 * @returns 前端支持的语言代码，不支持时返回 null
 */
export function tryNormalizeLanguage(value?: string | null): CubeLocale | null {
  if (!value) return null;
  const lower = value.trim().toLowerCase().replace(/_/g, '-');
  if (!lower) return null;

  const exact = supportedValues.find((item) => item.toLowerCase() === lower);
  if (exact) return exact as CubeLocale;

  // 中文按书写系统区分：Hant/TW/HK/MO 使用繁體，其余使用简体
  if (lower.startsWith('zh')) {
    const isHant = lower.includes('hant') || lower.endsWith('-tw') || lower.endsWith('-hk') || lower.endsWith('-mo');
    return isHant ? 'zh-TW' : 'zh-CN';
  }

  const prefix = lower.split('-')[0];
  const matched = supportedLanguages.find((item) => item.value.split('-')[0].toLowerCase() === prefix);
  return matched ? (matched.value as CubeLocale) : null;
}

/**
 * 归一化语言代码，不支持时回退英文
 * @param value 原始语言代码
 * @returns 前端支持的语言代码
 */
export function normalizeLanguage(value?: string | null): CubeLocale {
  return tryNormalizeLanguage(value) ?? 'en-US';
}

// 获取浏览器语言设置，命中支持列表则复用，否则回退英文
function getBrowserLanguage(): CubeLocale {
  return tryNormalizeLanguage(navigator.language) ?? 'en-US';
}

/**
 * 读取本地显式选择的语言
 * @returns 本地语言；未选择或不在前端词表内时返回 null
 */
export function getStoredLanguage(): CubeLocale | null {
  if (typeof localStorage === 'undefined') return null;
  return tryNormalizeLanguage(localStorage.getItem('cube-language'));
}

/**
 * 读取 URL 中的 `lang` 参数
 *
 * 与服务端「`?lang=` → Cookie → Accept-Language」的优先级保持一致，
 * 便于分享带语言的登录链接。
 * @returns URL 指定的语言；未指定或不支持时返回 null
 */
export function getUrlLanguage(): CubeLocale | null {
  if (typeof window === 'undefined') return null;
  return tryNormalizeLanguage(new URLSearchParams(window.location.search).get('lang'));
}

/**
 * 是否已显式选择语言
 * @returns URL 参数或本地存储存在有效语言时返回 true
 */
export function hasExplicitLanguage(): boolean {
  return !!(getUrlLanguage() || getStoredLanguage());
}

// 获取本地存储的语言设置或使用浏览器语言
function getLanguage(): CubeLocale {
  return getUrlLanguage() ?? getStoredLanguage() ?? getBrowserLanguage();
}

/** 侧栏与登录页文案（框架词表由 @newlifex/cube 随包带来，此键仅在本仓库承担界面文案） */
const SIDEBAR_MESSAGES: Record<
  CubeLocale,
  {
    'menu.sidebarTitle': string;
    'login.workspaceBadge': string;
    'login.brandTagline': string;
    'login.welcomeEyebrow': string;
    'login.formHeading': string;
    'login.formDescription': string;
    'login.brandDescription': string;
    'login.identity': string;
    'login.permissions': string;
    'login.audit': string;
    'login.noAccount': string;
    'login.registerNow': string;
  }
> = {
  'zh-CN': {
    'menu.sidebarTitle': '导航菜单',
    'login.workspaceBadge': '企业级统一管理平台',
    'login.brandTagline': '井然有序，从容协作。',
    'login.welcomeEyebrow': '欢迎回来',
    'login.formHeading': '登录你的工作空间',
    'login.formDescription': '请输入账号信息，继续使用{site}。',
    'login.brandDescription': '把成员、权限与业务入口安放得恰到好处，\n让每一次管理，都清晰而笃定。',
    'login.identity': '统一身份',
    'login.permissions': '细粒度权限',
    'login.audit': '可追溯审计',
    'login.noAccount': '还没有账号？',
    'login.registerNow': '立即注册',
  },
  'zh-TW': {
    'menu.sidebarTitle': '導航選單',
    'login.workspaceBadge': '協同工作空間',
    'login.brandTagline': '井然有序，從容協作',
    'login.welcomeEyebrow': '歡迎使用',
    'login.formHeading': '登入工作空間',
    'login.formDescription': '請選擇適合您的方式，驗證身分後繼續',
    'login.brandDescription': '集中管理成員、權限與業務入口。',
    'login.identity': '統一身分',
    'login.permissions': '細緻權限',
    'login.audit': '可追溯稽核',
    'login.noAccount': '還沒有帳號？',
    'login.registerNow': '立即註冊',
  },
  'en-US': {
    'menu.sidebarTitle': 'Navigation',
    'login.workspaceBadge': 'Collaboration workspace',
    'login.brandTagline': 'A clear place for focused work',
    'login.welcomeEyebrow': 'Welcome',
    'login.formHeading': 'Sign in to your workspace',
    'login.formDescription': 'Choose a sign-in method to verify your identity and continue.',
    'login.brandDescription': 'Manage people, permissions and apps in one place.',
    'login.identity': 'Unified identity',
    'login.permissions': 'Granular permissions',
    'login.audit': 'Audit trail',
    'login.noAccount': 'No account yet?',
    'login.registerNow': 'Register now',
  },
  'es-ES': {
    'menu.sidebarTitle': 'Navegación',
    'login.workspaceBadge': 'Espacio de colaboración',
    'login.brandTagline': 'Un espacio claro para trabajar con foco',
    'login.welcomeEyebrow': 'Te damos la bienvenida',
    'login.formHeading': 'Inicia sesión en tu espacio',
    'login.formDescription': 'Elige una forma de acceso para verificar tu identidad y continuar.',
    'login.brandDescription': 'Gestiona usuarios, permisos y aplicaciones en un solo lugar.',
    'login.identity': 'Identidad única',
    'login.permissions': 'Permisos detallados',
    'login.audit': 'Auditoría',
    'login.noAccount': '¿Sin cuenta?',
    'login.registerNow': 'Regístrate',
  },
  'de-DE': {
    'menu.sidebarTitle': 'Navigation',
    'login.workspaceBadge': 'Gemeinsamer Arbeitsbereich',
    'login.brandTagline': 'Ein klarer Platz für konzentriertes Arbeiten',
    'login.welcomeEyebrow': 'Willkommen',
    'login.formHeading': 'Im Arbeitsbereich anmelden',
    'login.formDescription': 'Wählen Sie eine Anmeldemethode, um Ihre Identität zu bestätigen.',
    'login.brandDescription': 'Benutzer, Rechte und Anwendungen zentral verwalten.',
    'login.identity': 'Eine Identität',
    'login.permissions': 'Feine Rechte',
    'login.audit': 'Prüfprotokoll',
    'login.noAccount': 'Noch kein Konto?',
    'login.registerNow': 'Jetzt registrieren',
  },
  'ja-JP': {
    'menu.sidebarTitle': 'ナビゲーション',
    'login.workspaceBadge': 'コラボレーションワークスペース',
    'login.brandTagline': '心地よく、集中できる場所',
    'login.welcomeEyebrow': 'ようこそ',
    'login.formHeading': 'ワークスペースにサインイン',
    'login.formDescription': 'サインイン方法を選択して、本人確認後に続けてください。',
    'login.brandDescription': 'メンバー、権限、アプリをまとめて管理。',
    'login.identity': '統一認証',
    'login.permissions': '細かな権限',
    'login.audit': '監査記録',
    'login.noAccount': 'アカウントがない場合は',
    'login.registerNow': '新規登録',
  },
  'fr-FR': {
    'menu.sidebarTitle': 'Navigation',
    'login.workspaceBadge': 'Espace de collaboration',
    'login.brandTagline': 'Un espace clair pour travailler sereinement',
    'login.welcomeEyebrow': 'Bienvenue',
    'login.formHeading': 'Connectez-vous à votre espace',
    'login.formDescription': 'Choisissez une méthode de connexion pour vérifier votre identité.',
    'login.brandDescription': 'Gérez membres, droits et applications au même endroit.',
    'login.identity': 'Identité unique',
    'login.permissions': 'Droits précis',
    'login.audit': 'Journal d’audit',
    'login.noAccount': 'Pas de compte ?',
    'login.registerNow': 'Créer un compte',
  },
  'pt-BR': {
    'menu.sidebarTitle': 'Navegação',
    'login.workspaceBadge': 'Espaço de colaboração',
    'login.brandTagline': 'Um lugar claro para trabalhar com foco',
    'login.welcomeEyebrow': 'Boas-vindas',
    'login.formHeading': 'Entre no seu espaço',
    'login.formDescription': 'Escolha uma forma de acesso para verificar sua identidade e continuar.',
    'login.brandDescription': 'Gerencie membros, permissões e aplicativos em um só lugar.',
    'login.identity': 'Identidade única',
    'login.permissions': 'Permissões granulares',
    'login.audit': 'Auditoria',
    'login.noAccount': 'Não tem conta?',
    'login.registerNow': 'Cadastre-se',
  },
  'ru-RU': {
    'menu.sidebarTitle': 'Навигация',
    'login.workspaceBadge': 'Рабочее пространство',
    'login.brandTagline': 'Ясное пространство для спокойной работы',
    'login.welcomeEyebrow': 'Добро пожаловать',
    'login.formHeading': 'Вход в рабочее пространство',
    'login.formDescription': 'Выберите способ входа, чтобы подтвердить свою личность.',
    'login.brandDescription': 'Управляйте пользователями, правами и приложениями в одном месте.',
    'login.identity': 'Единый вход',
    'login.permissions': 'Гибкие права',
    'login.audit': 'Журнал аудита',
    'login.noAccount': 'Нет аккаунта?',
    'login.registerNow': 'Регистрация',
  },
  'ko-KR': {
    'menu.sidebarTitle': '탐색 메뉴',
    'login.workspaceBadge': '협업 워크스페이스',
    'login.brandTagline': '집중할 수 있는 깔끔한 작업 공간',
    'login.welcomeEyebrow': '환영합니다',
    'login.formHeading': '워크스페이스 로그인',
    'login.formDescription': '인증 방법을 선택하여 본인 확인 후 계속하세요.',
    'login.brandDescription': '멤버, 권한 및 앱을 한곳에서 관리하세요.',
    'login.identity': '통합 인증',
    'login.permissions': '세부 권한',
    'login.audit': '감사 기록',
    'login.noAccount': '계정이 없으신가요?',
    'login.registerNow': '회원가입',
  },
  'ar-SA': {
    'menu.sidebarTitle': 'التنقل',
    'login.workspaceBadge': 'مساحة عمل تعاونية',
    'login.brandTagline': 'مساحة واضحة للعمل بتركيز',
    'login.welcomeEyebrow': 'مرحباً بك',
    'login.formHeading': 'تسجيل الدخول إلى مساحة العمل',
    'login.formDescription': 'اختر طريقة لتأكيد هويتك والمتابعة.',
    'login.brandDescription': 'أدر الأعضاء والصلاحيات والتطبيقات في مكان واحد.',
    'login.identity': 'هوية موحدة',
    'login.permissions': 'صلاحيات دقيقة',
    'login.audit': 'سجل التدقيق',
    'login.noAccount': 'ليس لديك حساب؟',
    'login.registerNow': 'سجل الآن',
  },
};

// 创建 i18n 实例
const i18n = createI18n({
  legacy: false, // 使用组合式 API
  locale: getLanguage(),
  fallbackLocale: 'en-US', // 英文为源文与兜底
  messages: {
    'zh-CN': zhCN,
    'zh-TW': zhTW,
    'en-US': enUS,
    'es-ES': esES,
    'de-DE': deDE,
    'ja-JP': jaJP,
    'fr-FR': frFR,
    'pt-BR': ptBR,
    'ru-RU': ruRU,
    'ko-KR': koKR,
    'ar-SA': arSA,
  },
  silentTranslationWarn: true,
});

// 合并本仓库新增的界面文案（以字面量键登记，无需改动上游词表包）
for (const [locale, messages] of Object.entries(SIDEBAR_MESSAGES)) {
  i18n.global.mergeLocaleMessage(locale, messages);
}

// 用户导航与用户详情页文案（Vue 皮肤特有，独立于共享包词表）
for (const [locale, messages] of Object.entries(USER_NAV_MESSAGES)) {
  i18n.global.mergeLocaleMessage(locale, messages);
}

// 初始化页面语言属性，保证首屏 <html lang>/<html dir> 与当前语言一致
if (typeof document !== 'undefined') {
  const lang = getLanguage();
  document.querySelector('html')?.setAttribute('lang', lang);
  document.querySelector('html')?.setAttribute('dir', lang === 'ar-SA' ? 'rtl' : 'ltr');
}

// 导出 i18n 实例
export default i18n;

/**
 * 切换语言的工具函数
 *
 * @param lang 语言代码
 * @param persist 是否写入本地偏好。用户显式切换为 true；自动跟随/站点锁定为 false
 * @param reload 是否整页刷新。菜单、字段、工作台数据由后端按请求语言返回，用户显式切换时需要刷新
 */
export function setLanguage(lang: CubeLocale, persist = true, reload = false) {
  const locale = normalizeLanguage(lang);
  i18n.global.locale.value = locale;
  if (persist && typeof localStorage !== 'undefined') {
    localStorage.setItem('cube-language', locale);
    syncQueryLanguage(locale);
  }
  document.querySelector('html')?.setAttribute('lang', locale);
  document.querySelector('html')?.setAttribute('dir', locale === 'ar-SA' ? 'rtl' : 'ltr');

  if (reload && typeof window !== 'undefined') window.location.reload();
}

/** 同步 URL 中已有的 lang 参数，避免刷新后被旧语言覆盖 */
function syncQueryLanguage(locale: CubeLocale) {
  if (typeof window === 'undefined') return;

  const url = new URL(window.location.href);
  if (!url.searchParams.has('lang')) return;

  url.searchParams.set('lang', locale);
  window.history.replaceState(null, '', url.pathname + url.search + url.hash);
}

/**
 * 解析站点语言下拉的可选语言
 *
 * 前端只提供已实现词表的 11 种语言；站点/租户白名单只做收窄，
 * 交集为空时回退本地全部语言，避免站点配置异常导致没有可选项。
 * @param language 站点语言设置
 * @returns 可选语言列表
 */
export function resolveSelectableLanguages(language?: SiteLanguageInput | null) {
  const allowed = new Set<CubeLocale>();
  for (const item of language?.options ?? []) {
    const normalized = tryNormalizeLanguage(item?.name);
    if (normalized) allowed.add(normalized);
  }
  if (!allowed.size) return supportedLanguages;

  const list = supportedLanguages.filter((item) => allowed.has(item.value));
  return list.length ? list : supportedLanguages;
}

/**
 * 解析站点语言
 *
 * 优先级：URL `?lang=` → 本地显式选择 → 站点 current → 站点 default → 浏览器 → 英文；
 * `locked` 时忽略本地选择强制使用 current/default；`options` 作为白名单。
 * @param language 站点语言设置
 * @returns 当前应使用的语言
 */
export function resolveSiteLocale(language?: SiteLanguageInput | null): CubeLocale {
  const allowed = new Set<CubeLocale>();
  for (const item of language?.options ?? []) {
    const normalized = tryNormalizeLanguage(item?.name);
    if (normalized) allowed.add(normalized);
  }
  const isAllowed = (value: CubeLocale | null): value is CubeLocale =>
    !!value && (allowed.size === 0 || allowed.has(value));

  const current = tryNormalizeLanguage(language?.current);
  const siteDefault = tryNormalizeLanguage(language?.default);

  if (language?.locked) {
    if (isAllowed(current)) return current;
    if (isAllowed(siteDefault)) return siteDefault;

    const lockedBrowser = getBrowserLanguage();
    if (isAllowed(lockedBrowser)) return lockedBrowser;

    return supportedLanguages.find((item) => allowed.size === 0 || allowed.has(item.value))?.value ?? 'en-US';
  }

  const explicit = getUrlLanguage() ?? getStoredLanguage();
  if (isAllowed(explicit)) return explicit;
  if (isAllowed(current)) return current;
  if (isAllowed(siteDefault)) return siteDefault;

  const browser = getBrowserLanguage();
  if (isAllowed(browser)) return browser;

  return supportedLanguages.find((item) => allowed.size === 0 || allowed.has(item.value))?.value ?? 'en-US';
}

/**
 * 应用站点下发的语言设置
 *
 * 自动跟随（无显式选择）与站点锁定不写 localStorage；本地选择被白名单排除时
 * 以服务端解析结果为准并纠正本地记录。
 * @param language 站点语言设置
 * @returns 应用后的语言
 */
export function applySiteLanguage(language?: SiteLanguageInput | null): CubeLocale {
  const resolved = resolveSiteLocale(language);
  const stored = getStoredLanguage();
  const selectable = resolveSelectableLanguages(language);
  const storedBlocked = !!stored && !!language?.options?.length && !selectable.some((item) => item.value === stored);

  if (resolved !== getCurrentLanguage()) setLanguage(resolved, false);
  if (storedBlocked && !language?.locked && typeof localStorage !== 'undefined') localStorage.setItem('cube-language', resolved);

  return resolved;
}

// 获取当前语言
export function getCurrentLanguage(): CubeLocale {
  return i18n.global.locale.value as CubeLocale;
}

/** 框架语言代码 → Element Plus locale 对象 */
export const elementPlusLocales = {
  'zh-CN': epZhCn,
  'zh-TW': epZhTw,
  'en-US': epEnUs,
  'es-ES': epEs,
  'de-DE': epDe,
  'ja-JP': epJa,
  'fr-FR': epFr,
  'pt-BR': epPt,
  'ru-RU': epRu,
  'ko-KR': epKo,
  'ar-SA': epAr,
} as const;

/**
 * 取当前语言对应的 Element Plus locale。
 * 未知语言回退中文（与 i18n 的 fallbackLocale 一致）。
 */
export function getEpLocale() {
  const lang = getCurrentLanguage();
  return elementPlusLocales[lang as keyof typeof elementPlusLocales] ?? epZhCn;
}

// 创建一个与 react-intl-universal 兼容的接口
export const intl = {
  get: (key: string) => {
    return {
      d: (defaultValue: string) => {
        const message = i18n.global.t(key);
        return message !== key ? message : defaultValue;
      },
    };
  },
  getHTML: (key: string) => {
    return {
      d: (defaultValue: string) => {
        const message = i18n.global.t(key);
        return message !== key ? message : defaultValue;
      },
    };
  },
  formatMessage: (options: { id: string; defaultMessage?: string }) => {
    const message = i18n.global.t(options.id);
    return message !== options.id ? message : options.defaultMessage || options.id;
  },
  formatHTMLMessage: (options: { id: string; defaultMessage?: string }) => {
    const message = i18n.global.t(options.id);
    return message !== options.id ? message : options.defaultMessage || options.id;
  },
  getLocale: () => i18n.global.locale.value,
  determineLocale: () => i18n.global.locale.value,
};
