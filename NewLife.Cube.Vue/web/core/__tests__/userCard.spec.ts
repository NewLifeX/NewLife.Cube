/**
 * 用户详情关联契约测试：默认回退、后端部分契约补齐、实体归一与查询模板替换。
 */
import { describe, expect, it } from 'vitest';
import {
  DEFAULT_USER_CARD,
  USER_CARD_TITLE_KEYS,
  buildRelationQuery,
  normalizeUserCardEntity,
  resolveUserCard,
} from '../utils/userCard';

describe('userCard —— 默认与解析', () => {
  it('无契约时使用默认六类关联与标准字段', () => {
    const card = resolveUserCard(null);
    expect(card.titleField).toBe('DisplayName');
    expect(card.subtitleField).toBe('Name');
    expect(card.relations.map((item) => item.key)).toEqual([
      'binds',
      'tokens',
      'sessions',
      'logs',
      'oauth',
      'notices',
    ]);
    expect(card.relations[5].query).toEqual({ userId: '{id}', channel: 'InApp' });
    expect(DEFAULT_USER_CARD.relations).toHaveLength(6);
  });

  it('后端只下发部分关系时解析并补齐内置维度', () => {
    const card = resolveUserCard({
      userCard: {
        titleField: 'Name',
        relations: [
          {
            key: 'TOKENS',
            title: 'Custom tokens',
            entity: 'Admin/UserToken/',
            query: { userId: '{id}', enable: 'true' },
          },
          { key: 'tokens', entity: 'Admin/UserToken' },
          { key: 'bad' },
        ],
      },
    });
    expect(card.titleField).toBe('Name');
    const tokens = card.relations.find((item) => item.key === 'tokens');
    expect(tokens).toMatchObject({
      title: 'Custom tokens',
      entity: '/Admin/UserToken',
      query: { userId: '{id}', enable: 'true' },
      sort: 'Id',
      desc: true,
    });
    expect(card.relations.map((item) => item.key)).toEqual([
      'tokens',
      'binds',
      'sessions',
      'logs',
      'oauth',
      'notices',
    ]);
  });

  it('非对象契约回退默认配置', () => {
    expect(resolveUserCard({ userCard: 'bad' }).relations).toHaveLength(6);
  });

  it('实体与查询模板归一', () => {
    expect(normalizeUserCardEntity(' Admin/UserToken/ ')).toBe('/Admin/UserToken');
    expect(normalizeUserCardEntity('')).toBe('');
    expect(buildRelationQuery({ key: 'notices', entity: 'x', query: { userId: '{id}', channel: 'InApp' } }, 42)).toEqual({
      userId: '42',
      channel: 'InApp',
    });
  });

  it('标准关联键都能映射到本地化词表', () => {
    for (const key of ['binds', 'tokens', 'sessions', 'logs', 'oauth', 'notices']) {
      expect(USER_CARD_TITLE_KEYS[key]).toBeTruthy();
    }
  });
});
