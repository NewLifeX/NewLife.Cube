import arSA from './locales/ar';
import deDE from './locales/de';
import enUS from './locales/en-US';
import esES from './locales/es';
import frFR from './locales/fr';
import jaJP from './locales/ja';
import koKR from './locales/ko';
import ptBR from './locales/pt';
import ruRU from './locales/ru';
import zhCN from './locales/zh-CN';
import zhTW from './locales/zh-TW';

/** 词表。键为规范界面文案键，值为当前语言译文 */
export type CubeMessages = Record<string, string>;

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

/** 规范语言代码 */
export type CubeLocale = (typeof supportedLanguages)[number]['value'];

/** 全部语言词表。皮肤可直接传给 vue-i18n / react-i18next 等运行时 */
export const messages: Record<CubeLocale, CubeMessages> = {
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
};

const supportedValues = supportedLanguages.map((item) => item.value) as readonly string[];

/**
 * 将语言代码归一化到已实现的 11 种区域语言。
 *
 * 裸语言码（en）与未收录区域（de-AT）按前缀映射，中文按书写系统区分繁简；
 * 完全不支持的语言返回 null，由调用方决定回退。
 * @param value 原始语言代码
 * @returns 支持的语言代码，不支持时返回 null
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
 * 归一化语言代码，不支持时回退英文。
 * @param value 原始语言代码
 * @returns 支持的语言代码
 */
export function normalizeLanguage(value?: string | null): CubeLocale {
  return tryNormalizeLanguage(value) ?? 'en-US';
}

/**
 * 按规范键取译文。未命中时返回 fallback；没有 fallback 时返回 key。
 * @param locale 语言
 * @param key 规范文案键
 * @param fallback 未命中时的兜底文案
 * @returns 译文
 */
export function translate(locale: CubeLocale, key: string, fallback?: string): string {
  const table = messages[locale] ?? messages['en-US'];
  const text = table[key];
  if (text != null && text !== '') return text;
  if (fallback != null) return fallback;
  return key;
}

/**
 * 创建指定语言的翻译函数。
 * @param locale 语言
 * @returns 翻译函数
 */
export function createTranslator(locale: CubeLocale) {
  return (key: string, fallback?: string) => translate(locale, key, fallback);
}

/**
 * 中文原文 → 规范键反查表。
 *
 * 供仍以中文原文作为 key 的皮肤复用共享词表；同一中文原文对应多个规范键时取首个，
 * 需要精确控制时用 `sourceAliases` 覆盖。
 */
export const sourceAliases: Record<string, string> = buildSourceAliases();

function buildSourceAliases(): Record<string, string> {
  const result: Record<string, string> = {};
  for (const [key, value] of Object.entries(messages['zh-CN'])) {
    if (!value || value === key) continue;
    if (result[value] == null) result[value] = key;
  }
  return result;
}

/**
 * 按中文原文或规范键翻译。
 *
 * 先查反查表，再按规范键查词表；都未命中时返回原文。
 * @param locale 语言
 * @param source 中文原文或规范键
 * @param fallback 未命中时的兜底文案
 * @returns 译文
 */
export function translateSource(locale: CubeLocale, source: string, fallback?: string): string {
  const key = sourceAliases[source] ?? source;
  const text = translate(locale, key, undefined);
  if (text !== key) return text;
  if (fallback != null) return fallback;
  return source;
}
