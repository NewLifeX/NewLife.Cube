/**
 * 共享界面词表入口。
 *
 * 皮肤可直接使用 `messages` 配置自己的 i18n 运行时，或用 `translate` / `translateSource`
 * 做轻量翻译；`translateSource` 兼容仍以中文原文作为 key 的皮肤。
 */
export {
  createTranslator,
  messages,
  normalizeLanguage,
  sourceAliases,
  supportedLanguages,
  translate,
  translateSource,
  tryNormalizeLanguage,
} from './i18n/index';
export type { CubeLocale, CubeMessages } from './i18n/index';
