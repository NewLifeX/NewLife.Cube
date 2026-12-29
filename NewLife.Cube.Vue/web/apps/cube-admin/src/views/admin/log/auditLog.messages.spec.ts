import { describe, expect, it } from 'vitest';
import { auditLogMessages } from './auditLog.messages';

describe('审计日志页词表', () => {
  it('简体、繁体与英文字典键集合一致且没有空文案', () => {
    const keys = Object.keys(auditLogMessages['zh-CN']).sort();
    expect(Object.keys(auditLogMessages['zh-TW']).sort()).toEqual(keys);
    expect(Object.keys(auditLogMessages['en-US']).sort()).toEqual(keys);
    for (const locale of ['zh-CN', 'zh-TW', 'en-US'] as const) {
      for (const key of keys) {
        expect(auditLogMessages[locale][key]?.trim(), `${locale}:${key}`).not.toBe('');
      }
    }
  });

  it('中文文案不含占位前后的多余空格', () => {
    expect(auditLogMessages['zh-CN']['auditLog.detailNarrativeSuccess']).toBe(
      '{user}的这次「{action}」操作已成功记录。',
    );
    expect(auditLogMessages['zh-TW']['auditLog.detailNarrativeFailed']).toBe(
      '{user}的這次「{action}」操作未成功，請搭配下方紀錄判斷原因。',
    );
  });
});
