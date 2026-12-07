import { computed, ref, watch } from 'vue';
import { useRoute } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage, ElMessageBox } from 'element-plus';
import { request } from '@newlifex/cube-vue/core/utils/request';
import { useUserStore } from '@newlifex/cube-vue/core/stores/user';
import {
  createRequestSerial,
  filterTenantRoles,
  hasMemberId,
  memberGuard,
  readPageTotal,
  readRecord,
  readRecordList,
  readTenantId,
  shouldLoadNextMemberPage,
  toMemberRow,
  type TenantMemberRow,
  type TenantRoleOption,
} from '@newlifex/cube-vue/core/utils/tenantMember';

/** 租户成员管理：列表、添加、启用停用、移除。保护规则与后端一致，按钮先藏起来 */
export function useTenantMembers() {
  const route = useRoute();
  const { t } = useI18n();
  const userStore = useUserStore();

  const tenantId = computed(() => readTenantId(route.query as Record<string, unknown>));
  const tenantName = ref('');
  const managerId = ref(0);
  const members = ref<TenantMemberRow[]>([]);
  const roles = ref<TenantRoleOption[]>([]);
  const loading = ref(false);
  const acting = ref(false);
  const userId = ref<number | undefined>();
  const roleIds = ref<number[]>([]);

  const selfId = computed(() => Number(userStore.userInfo?.id) || 0);
  const loads = createRequestSerial();

  function guardOf(row: TenantMemberRow): 'admin' | 'self' | null {
    return memberGuard(row.userId, managerId.value, selfId.value);
  }

  /** 按页拉完当前租户的成员。接口仍分页，不能只拿第一页就当成全部 */
  async function loadAllMembers(id: number, token: number): Promise<Record<string, unknown>[]> {
    const pageSize = 200;
    const rows: Record<string, unknown>[] = [];
    let pageIndex = 1;
    let total: number | null = null;
    while (pageIndex <= 50) {
      if (!loads.isCurrent(token)) return [];
      const res = await request.get('/Admin/TenantUser', { params: { tenantId: id, pageIndex, pageSize } });
      if (!loads.isCurrent(token)) return [];
      const chunk = readRecordList(res);
      total = readPageTotal(res) ?? total;
      rows.push(...chunk);
      if (!shouldLoadNextMemberPage(rows.length, chunk.length, pageSize, total)) break;
      pageIndex += 1;
    }
    return rows;
  }

  async function load(): Promise<void> {
    const token = loads.next();
    const id = tenantId.value;
    if (id <= 0) {
      members.value = [];
      tenantName.value = '';
      managerId.value = 0;
      roles.value = [];
      // 这次调用已经换成新令牌。不把 loading 放下的话，上一笔请求的 finally 也不会再碰它。
      loading.value = false;
      return;
    }
    loading.value = true;
    try {
      const [tenantRes, roleRes] = await Promise.all([
        request.get(`/Admin/Tenant/${id}`),
        request.get('/Admin/Role', { params: { pageSize: 200 } }),
      ]);
      const memberRows = await loadAllMembers(id, token);
      if (!loads.isCurrent(token) || tenantId.value !== id) return;
      const tenant = readRecord(tenantRes);
      tenantName.value = String(tenant.name ?? tenant.Name ?? '');
      managerId.value = Number(tenant.managerId ?? tenant.ManagerId ?? 0) || 0;
      members.value = memberRows.map(toMemberRow);
      roles.value = filterTenantRoles(readRecordList(roleRes), tenant.roleIds ?? tenant.RoleIds);
    } catch {
      if (!loads.isCurrent(token)) return;
      members.value = [];
      ElMessage.error(t('common.loadFailed'));
    } finally {
      if (loads.isCurrent(token)) loading.value = false;
    }
  }

  async function addMember(): Promise<void> {
    if (!userId.value) {
      ElMessage.warning(t('tenantMember.needUser'));
      return;
    }
    acting.value = true;
    try {
      await request.post('/Admin/TenantUser/AddMember', null, {
        params: { tenantId: tenantId.value, userId: userId.value, roleIds: roleIds.value.join(',') },
      });
      ElMessage.success(t('tenantMember.add'));
      userId.value = undefined;
      roleIds.value = [];
      await load();
    } catch {
      /* 请求层已提示 */
    } finally {
      acting.value = false;
    }
  }

  async function toggleMember(row: TenantMemberRow): Promise<void> {
    if (!hasMemberId(row)) {
      ElMessage.error(t('common.operationFailed'));
      return;
    }
    if (guardOf(row) === 'admin' && row.enable) return;
    acting.value = true;
    try {
      await request.post('/Admin/TenantUser/ToggleMember', null, {
        params: { id: row.id, enable: !row.enable },
      });
      await load();
    } catch {
      /* 请求层已提示 */
    } finally {
      acting.value = false;
    }
  }

  async function removeMember(row: TenantMemberRow): Promise<void> {
    if (!hasMemberId(row)) {
      ElMessage.error(t('common.operationFailed'));
      return;
    }
    if (guardOf(row)) return;
    try {
      await ElMessageBox.confirm(t('tenantMember.removeConfirm'), t('tenantMember.remove'), { type: 'warning' });
    } catch {
      return;
    }
    acting.value = true;
    try {
      await request.post('/Admin/TenantUser/RemoveMember', null, { params: { id: row.id } });
      await load();
    } catch {
      /* 请求层已提示 */
    } finally {
      acting.value = false;
    }
  }

  watch(tenantId, (id, prev) => {
    if (id === prev) return;
    userId.value = undefined;
    roleIds.value = [];
    members.value = [];
    tenantName.value = '';
    managerId.value = 0;
    roles.value = [];
    void load();
  });

  return {
    tenantId,
    tenantName,
    members,
    roles,
    loading,
    acting,
    userId,
    roleIds,
    guardOf,
    load,
    addMember,
    toggleMember,
    removeMember,
  };
}
