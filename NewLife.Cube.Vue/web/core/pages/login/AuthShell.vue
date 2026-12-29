<!--
  登录 / 注册 / 找回密码 / 账号激活 共用的认证壳层

  视觉对齐 Vue 设计稿：47 / 53 对开卡片，左侧品牌与山水渐变（主题令牌驱动），
  右侧单列表单；≤992px 收为顶部短横幅 + 单列表单。配色全部来自 --el-* 与
  --wb-* 主题令牌，深浅色随 html.dark 自动切换；自定义登录背景由页面读取并校验后传入。
-->
<template>
  <div class="login-page">
    <div class="login-backdrop" aria-hidden="true">
      <span class="mist mist-a"></span>
      <span class="mist mist-b"></span>
      <svg viewBox="0 0 1440 960" preserveAspectRatio="none" focusable="false">
        <g fill="none" stroke="currentColor" stroke-width="1">
          <path d="M-80 760C170 620 340 800 560 660S980 560 1210 620s290-50 360-8" />
          <path d="M-60 810C190 670 360 850 580 710s420-100 650-40 280-50 340-18" />
          <path d="M-40 860C210 720 380 900 600 760s420-100 650-40 280-50 320-18" />
        </g>
      </svg>
    </div>

    <main
      v-loading="loading"
      class="login-shell login-card"
      :class="{ 'has-custom-background': showCustomBackground }"
    >
      <!-- 左侧品牌与山水；自定义页面可通过 #showcase 完全替换 -->
      <slot
        name="showcase"
        :showcase-style="showcaseStyle"
        :system-name="systemName"
        :logo-src="logoSrc"
      >
      <section class="login-showcase" :class="showcaseClass" :style="showcaseStyle">
        <svg
          class="showcase-scene"
          viewBox="0 0 560 680"
          preserveAspectRatio="xMidYMid slice"
          aria-hidden="true"
          focusable="false"
        >
          <circle class="scene-sun" cx="420" cy="142" r="82" />
          <circle class="scene-sun-ring" cx="420" cy="142" r="112" />
          <path class="scene-ridge ridge-back" d="M0 500c90-86 160-128 228-126 80 2 120 84 202 54 63-23 99-88 180-85L720 720H0Z" />
          <path class="scene-ridge ridge-mid" d="M0 566c111-49 178-87 250-64 82 26 129 97 216 64 59-22 91-70 154-70L720 720H0Z" />
          <path class="scene-ridge ridge-front" d="M0 626c122-58 218-58 311-26 85 29 148 53 223 6 52-33 88-42 132-37L720 720H0Z" />
          <g class="scene-lines">
            <path d="M-20 598c135-64 239-48 320-24 101 30 156 44 235-9 48-32 98-47 165-37" />
            <path d="M-20 622c142-57 238-41 321-17 109 32 171 38 240-15 44-34 93-48 160-38" />
            <path d="M-20 650c142-50 247-38 325-14 112 34 177 29 249-23 43-31 88-43 150-36" />
          </g>
        </svg>

        <div class="showcase-top">
          <span class="brand-tile">
            <img v-if="logoSrc" :src="logoSrc" class="brand-logo" alt="logo" />
            <svg
              v-else
              class="brand-logo brand-logo--default"
              viewBox="0 0 40 40"
              aria-hidden="true"
              focusable="false"
            >
              <g class="logo-petal">
                <path d="M20 20C14.2 17.9 12.1 11.5 15.5 7.2 18.6 3.2 24.4 4.4 25.9 8.8 27.1 12.7 24.9 17.4 20 20Z" />
                <path d="M20 20C14.2 17.9 12.1 11.5 15.5 7.2 18.6 3.2 24.4 4.4 25.9 8.8 27.1 12.7 24.9 17.4 20 20Z" transform="rotate(90 20 20)" />
                <path d="M20 20C14.2 17.9 12.1 11.5 15.5 7.2 18.6 3.2 24.4 4.4 25.9 8.8 27.1 12.7 24.9 17.4 20 20Z" transform="rotate(180 20 20)" />
                <path d="M20 20C14.2 17.9 12.1 11.5 15.5 7.2 18.6 3.2 24.4 4.4 25.9 8.8 27.1 12.7 24.9 17.4 20 20Z" transform="rotate(270 20 20)" />
              </g>
              <circle class="logo-dot" cx="20" cy="20" r="3.2" />
              <circle class="logo-core" cx="20" cy="20" r="1.3" />
            </svg>
          </span>
          <div class="brand-copy">
            <p class="brand-name">{{ systemName }}</p>
            <p class="brand-subtitle">{{ t('login.brandSubtitle') }}</p>
          </div>
        </div>

        <div class="showcase-copy">
          <span class="showcase-kicker">{{ t('login.workspaceBadge') }}</span>
          <p class="showcase-title">
            <span v-for="(line, index) in brandTitleLines" :key="index" class="showcase-title-line">{{ line }}</span>
          </p>
          <p class="showcase-desc">{{ showcaseDescription }}</p>
          <div class="showcase-tags">
            <span><i></i>{{ t('login.tagIdentity') }}</span>
            <span><i></i>{{ t('login.tagPermission') }}</span>
            <span><i></i>{{ t('login.tagAudit') }}</span>
          </div>
        </div>

        <div class="showcase-foot">
          <span class="showcase-foot-name">{{ systemName }}</span>
          <span v-if="siteConfig?.version" class="showcase-foot-version">{{ siteConfig.version }}</span>
        </div>
      </section>
      </slot>

      <!-- 右侧单列表单 -->
      <section class="login-panel" :class="panelClass" :aria-labelledby="headingId">
        <slot name="utility" :show-language="showLanguage">
          <div class="login-utility">
            <LanguageSwitch
              v-if="showLanguage"
              class="login-language"
              @change="onLanguageChange"
            />
          </div>
        </slot>

        <!-- 自定义页面只需替换外层 div.login-body 时使用 #body；
             默认插槽仍由调用方传入，登录表单组件无需改动。 -->
        <slot name="body">
          <div class="login-body" :class="bodyClass" :style="bodyStyle">
            <div class="login-form-wrap">
              <slot name="top" />
              <slot name="heading">
                <header class="login-heading">
                  <span v-if="eyebrow" class="heading-eyebrow">{{ eyebrow }}</span>
                  <h1 :id="headingId">{{ title }}</h1>
                  <p v-if="description">{{ description }}</p>
                </header>
              </slot>
              <slot />
            </div>
          </div>
        </slot>

        <slot name="footer" :copyright="copyright" :registration="registration">
          <footer v-if="copyright || registration" class="login-footer">
            <div v-if="copyright" class="footer-copy" v-html="copyright"></div>
            <div v-if="registration" class="footer-registration">{{ registration }}</div>
          </footer>
        </slot>
      </section>
    </main>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import type { CSSProperties } from 'vue';
import LanguageSwitch from '../../components/LanguageSwitch.vue';
import { getConfig } from '../../configure';
import { useSiteStore } from '../../stores/site';
import { sanitizeHtml } from '../../utils/sanitize';
import { sanitizeLoginBackground } from './loginBackground';

const props = withDefaults(
  defineProps<{
    /** 右侧表单标题 */
    title: string;
    /** 标题上方的引导小字 */
    eyebrow?: string;
    /** 标题下方的说明文字 */
    description?: string;
    /** 左侧品牌区说明；为空时回退到通用登录说明 */
    brandDescription?: string;
    /** 右侧标题元素 id，供 aria-labelledby 指向 */
    headingId?: string;
    /** 已由页面读取并校验的登录背景地址 */
    backgroundImage?: string;
    /** 是否展示加载遮罩 */
    loading?: boolean;
    /** 自定义左侧品牌区 class */
    showcaseClass?: string | string[] | Record<string, boolean>;
    /** 自定义右侧表单面板 class */
    panelClass?: string | string[] | Record<string, boolean>;
    /** 自定义 div.login-body class */
    bodyClass?: string | string[] | Record<string, boolean>;
    /** 自定义 div.login-body 内联样式 */
    bodyStyle?: CSSProperties;
  }>(),
  {
    eyebrow: '',
    description: '',
    brandDescription: '',
    headingId: 'auth-heading',
    backgroundImage: '',
    loading: false,
    showcaseClass: undefined,
    panelClass: undefined,
    bodyClass: undefined,
    bodyStyle: undefined,
  },
);

const emit = defineEmits<{
  /** 语言切换完成；页面可借此刷新按语言返回的站点文案 */
  (e: 'language-change', language: string): void;
}>();

const { t } = useI18n();
const siteStore = useSiteStore();
const config = getConfig();

/** 站点配置（品牌名、Logo、语言开关与页脚） */
const siteConfig = computed(() => siteStore.config);
/** 系统名称；未配置时使用默认名 */
const systemName = computed(() => siteConfig.value?.name || t('login.defaultSystemName'));
/** 左侧品牌说明；管理员配置了登录提示时优先使用 */
const showcaseDescription = computed(() => props.brandDescription || t('login.brandDescription'));
/** 品牌主标题：在中文逗号处断成两行，贴近设计稿的节奏；无逗号的语种保持单行 */
const brandTitleLines = computed(() => {
  const title = t('login.brandTagline');
  const index = title.indexOf('，');
  return index > 0 ? [title.slice(0, index + 1), title.slice(index + 1)] : [title];
});

/** 站点锁定语言或关闭切换入口时不显示语言下拉 */
const showLanguage = computed(
  () => siteConfig.value?.language?.locked !== true && siteConfig.value?.language?.allowSwitch !== false,
);

/** Logo 地址：站点配置优先，空时回退前端 config.base.logo（与导航栏口径一致） */
const logoSrc = computed(() => {
  const logo = siteConfig.value?.logo || config.base?.logo || '';
  if (!logo) return '';
  if (/^https?:\/\//i.test(logo)) return logo;
  if (logo.startsWith('//')) return `${window.location.protocol}${logo}`;
  return logo;
});

/** 再次校验背景地址，避免不可信值进入内联样式的 url() */
const safeBackground = computed(() => sanitizeLoginBackground(props.backgroundImage));
const showCustomBackground = computed(() => !!safeBackground.value);
const showcaseStyle = computed<CSSProperties | undefined>(() =>
  safeBackground.value ? { backgroundImage: `url("${safeBackground.value}")` } : undefined,
);

/** 版权 HTML 清洗后再渲染，避免站点配置被注入脚本 */
const copyright = computed(() => sanitizeHtml(siteConfig.value?.copyright || ''));
const registration = computed(() => siteConfig.value?.registration || '');

function onLanguageChange(language: string): void {
  emit('language-change', language);
}
</script>

<style scoped>
/* 页面底色、晨雾与远山线条：全部来自主题令牌，随六套主题与深浅色自动切换。 */
.login-page {
  box-sizing: border-box;
  position: relative;
  isolation: isolate;
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 100vh;
  min-height: 100dvh;
  padding: 28px 34px;
  overflow-x: hidden;
  color: var(--el-text-color-primary);
  background: var(--wb-login-bg, var(--el-bg-color-page));
}

.login-backdrop {
  position: absolute;
  inset: 0;
  z-index: 0;
  overflow: hidden;
  color: var(--wb-login-lines, transparent);
  pointer-events: none;
}

.login-backdrop svg {
  position: absolute;
  left: 0;
  bottom: 0;
  width: 100%;
  height: 100%;
}

.mist {
  position: absolute;
  border-radius: 50%;
  pointer-events: none;
}

.mist-a {
  top: -260px;
  right: -160px;
  width: 680px;
  height: 680px;
  background: radial-gradient(circle, var(--wb-login-mist-a, transparent) 0%, transparent 68%);
}

.mist-b {
  left: -230px;
  bottom: -330px;
  width: 740px;
  height: 740px;
  background: radial-gradient(circle, var(--wb-login-mist-b, transparent) 0%, transparent 68%);
}

.login-shell {
  box-sizing: border-box;
  position: relative;
  z-index: 1;
  display: grid;
  grid-template-columns: 47% 53%;
  width: min(1120px, 100%);
  height: min(800px, calc(100dvh - 92px));
  min-height: 600px;
  overflow: hidden;
  border: 1px solid var(--el-border-color);
  border-radius: 26px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--wb-login-card-shadow, var(--el-box-shadow));
}

/* ── 左侧：品牌 + 山水 ───────────────────────────────────────────── */
.login-showcase {
  box-sizing: border-box;
  position: relative;
  isolation: isolate;
  display: flex;
  flex-direction: column;
  min-width: 0;
  overflow: hidden;
  padding: 34px 38px 28px;
  color: var(--wb-hero-text, var(--el-color-white));
  background-color: var(--el-color-primary-dark-2);
  background-image: var(--wb-hero-gradient, linear-gradient(116deg, var(--el-color-primary-dark-2), var(--el-color-primary)));
  background-position: center;
  background-size: cover;
}

/* 自定义背景图时压一层暗色渐变，保证品牌文字与按钮区域可读。 */
.login-shell.has-custom-background .login-showcase::after {
  content: '';
  position: absolute;
  inset: 0;
  z-index: 1;
  pointer-events: none;
  background: linear-gradient(
    180deg,
    color-mix(in srgb, var(--el-color-black) 44%, transparent),
    color-mix(in srgb, var(--el-color-black) 26%, transparent)
  );
}

.showcase-scene {
  position: absolute;
  inset: 0;
  z-index: 0;
  width: 100%;
  height: 100%;
  pointer-events: none;
}

.scene-sun {
  fill: var(--wb-hero-sun, var(--el-color-white));
  opacity: 0.34;
}

.scene-sun-ring {
  fill: none;
  stroke: var(--wb-hero-sun, var(--el-color-white));
  stroke-width: 1;
  opacity: 0.24;
}

.scene-ridge {
  fill: var(--wb-hero-text, var(--el-color-white));
}

.ridge-back {
  opacity: 0.05;
}

.ridge-mid {
  opacity: 0.075;
}

.ridge-front {
  opacity: 0.11;
}

.scene-lines {
  fill: none;
  stroke: var(--wb-hero-text, var(--el-color-white));
  stroke-width: 1;
  opacity: 0.14;
}

.showcase-top {
  position: relative;
  z-index: 2;
  display: flex;
  align-items: center;
  gap: 11px;
  min-width: 0;
}

.brand-tile {
  display: grid;
  flex: none;
  place-items: center;
  width: 34px;
  height: 34px;
  overflow: hidden;
  border-radius: 10px;
  background: color-mix(in srgb, var(--wb-hero-text, var(--el-color-white)) 22%, transparent);
}

.brand-logo {
  width: 30px;
  height: 30px;
  object-fit: contain;
}

.brand-logo--default {
  width: 26px;
  height: 26px;
}

.brand-logo--default .logo-petal {
  fill: var(--el-color-primary);
}

.brand-logo--default .logo-dot {
  fill: var(--wb-hero-text, var(--el-color-white));
}

.brand-logo--default .logo-core {
  fill: var(--el-color-primary);
}

.brand-copy {
  min-width: 0;
}

.brand-name {
  margin: 0;
  color: var(--wb-hero-text, var(--el-color-white));
  font-size: 14px;
  font-weight: 600;
  line-height: 1.45;
  letter-spacing: 0.04em;
  overflow-wrap: anywhere;
}

.brand-subtitle {
  margin: 2px 0 0;
  color: var(--wb-hero-muted, var(--el-color-white));
  font-size: 10px;
  letter-spacing: 0.12em;
  text-transform: uppercase;
}

.showcase-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-top: 18px;
}

.showcase-tags span {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 5px 10px;
  border: 1px solid color-mix(in srgb, var(--wb-hero-text, var(--el-color-white)) 18%, transparent);
  border-radius: 999px;
  color: var(--wb-hero-text, var(--el-color-white));
  font-size: 11px;
}

.showcase-tags i {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--wb-hero-sun, var(--el-color-warning));
}

.showcase-copy {
  position: relative;
  z-index: 2;
  max-width: 430px;
  margin: auto 0;
  padding-bottom: 18px;
}

.showcase-kicker {
  display: inline-flex;
  align-items: center;
  gap: 9px;
  margin-bottom: 17px;
  color: var(--wb-hero-sun, var(--el-color-white));
  font-size: 11px;
  font-weight: 500;
  line-height: 1.5;
  letter-spacing: 0.18em;
}

.showcase-kicker::before {
  content: '';
  width: 24px;
  height: 1px;
  background: currentColor;
  opacity: 0.76;
}

.showcase-title {
  margin: 0 0 18px;
  color: var(--wb-hero-text, var(--el-color-white));
  font-size: clamp(28px, 3.4vw, 42px);
  font-weight: 600;
  line-height: 1.34;
  letter-spacing: 0.025em;
  text-wrap: balance;
  overflow-wrap: anywhere;
}

.showcase-title-line {
  display: block;
}

.showcase-desc {
  margin: 0;
  color: var(--wb-hero-muted, var(--wb-hero-text, var(--el-color-white)));
  font-size: 12.5px;
  line-height: 1.95;
  letter-spacing: 0.025em;
  overflow-wrap: anywhere;
}

.showcase-foot {
  position: relative;
  z-index: 2;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  min-width: 0;
  color: var(--wb-hero-muted, var(--wb-hero-text, var(--el-color-white)));
  font-size: 10px;
  line-height: 1.5;
  letter-spacing: 0.03em;
}

.showcase-foot-name,
.showcase-foot-version {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

/* ── 右侧：单列表单 ──────────────────────────────────────────────── */
.login-panel {
  box-sizing: border-box;
  position: relative;
  display: flex;
  flex-direction: column;
  min-width: 0;
  min-height: 0;
  padding: 25px 44px 20px;
  background: var(--el-bg-color-overlay);
}

.login-utility {
  display: flex;
  flex: none;
  justify-content: flex-end;
  min-height: 31px;
}

.login-language {
  flex: none;
}

.login-language :deep(.el-dropdown-link) {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  height: 31px;
  padding: 0 8px;
  border-radius: 8px;
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  line-height: 1;
  cursor: pointer;
  transition: background-color 0.15s ease, color 0.15s ease;
}

.login-language :deep(.el-dropdown-link:hover) {
  color: var(--el-text-color-primary);
  background: var(--el-fill-color-light);
}

.login-language :deep(.el-dropdown-link:focus-visible) {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 2px;
}

.login-body {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-height: 0;
  overflow-y: auto;
}

.login-form-wrap {
  box-sizing: border-box;
  width: 100%;
  max-width: 388px;
  margin: auto;
  padding: 3px 0 10px;
}

.login-heading {
  margin-bottom: 19px;
}

.login-heading .heading-eyebrow {
  display: block;
  margin-bottom: 6px;
  color: var(--el-color-primary);
  font-size: 10.5px;
  font-weight: 600;
  line-height: 1.5;
  letter-spacing: 0.12em;
}

.login-heading h1 {
  margin: 0 0 7px;
  color: var(--el-text-color-primary);
  font-size: 24px;
  font-weight: 650;
  line-height: 1.36;
  letter-spacing: 0.005em;
  overflow-wrap: anywhere;
}

.login-heading p {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.7;
  overflow-wrap: anywhere;
}

.login-footer {
  display: flex;
  flex: none;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 14px;
  color: var(--el-text-color-secondary);
  font-size: 10px;
  line-height: 1.6;
  letter-spacing: 0.01em;
}

.footer-copy {
  max-width: 100%;
  color: var(--el-text-color-secondary);
  font-size: 10px;
  line-height: 1.6;
  overflow-wrap: anywhere;
}

/* 版权 HTML 来自后端配置：图片与表格不得撑破表单区。 */
.footer-copy :deep(img) {
  max-width: 100%;
  max-height: 160px;
  object-fit: contain;
}

.footer-copy :deep(table) {
  max-width: 100%;
}

.footer-copy :deep(a) {
  color: var(--el-color-primary);
  text-decoration: none;
}

.footer-registration {
  color: var(--el-text-color-secondary);
  font-size: 10px;
  line-height: 1.6;
}

/* ── 响应式：≤992 单列 + 顶部短横幅 ─────────────────────────────── */
@media (max-width: 992px) {
  .login-page {
    align-items: flex-start;
    padding: 22px 18px;
  }

  .login-shell {
    grid-template-columns: minmax(0, 1fr);
    width: min(560px, 100%);
    height: auto;
    min-height: 0;
  }

  .login-showcase {
    min-height: 238px;
    padding: 26px 30px 24px;
  }

  .showcase-scene {
    right: 0;
    left: auto;
    width: 75%;
  }

  .showcase-copy {
    margin: 31px 0 0;
    padding: 0;
  }

  .showcase-title {
    margin-bottom: 9px;
    font-size: 30px;
  }

  .showcase-desc {
    margin-bottom: 0;
  }

  .showcase-foot {
    display: none;
  }

  .login-panel {
    padding: 24px 30px 20px;
  }

  .login-body {
    overflow: visible;
  }

  .login-form-wrap {
    max-width: 420px;
  }
}

@media (max-width: 760px) {
  .login-showcase {
    min-height: 210px;
    padding: 22px 22px 20px;
  }

  .showcase-title {
    font-size: 27px;
  }

  .showcase-desc {
    font-size: 11.5px;
  }

  .login-panel {
    padding: 20px 22px 18px;
  }

  .login-utility {
    margin-right: -8px;
  }

  .login-footer {
    flex-direction: column;
    gap: 3px;
    margin-top: 16px;
    text-align: center;
  }
}

@media (max-width: 480px) {
  .login-page {
    padding: 12px;
  }

  .login-shell {
    border-radius: 20px;
  }

  .login-showcase {
    padding: 20px 18px 18px;
  }

  .login-panel {
    padding: 18px 18px 16px;
  }

  .login-heading h1 {
    font-size: 22px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .login-language :deep(.el-dropdown-link) {
    transition: none;
  }
}
</style>
