import { computed, ref } from 'vue';
import { useRoute } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage, ElMessageBox } from 'element-plus';
import { request } from '@newlifex/cube-vue/core/utils/request';
import { useUserStore } from '@newlifex/cube-vue/core/stores/user';
import {
  filterTenantRoles,
  memberGuard,
  readRecord,
  readRecordList,
  readTenantId,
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

  function guardOf(row: TenantMemberRow): 'admin' | 'self' | null {
    return memberGuard(row.userId, managerId.value, selfId.value);
  }

  async function load(): Promise<void> {
    if (tenantId.value <= 0) {
      members.value = [];
      return;
    }
    loading.value = true;
    try {
      const [tenantRes, memberRes, roleRes] = await Promise.all([
        request.get(`/Admin/Tenant/${tenantId.value}`),
        request.get('/Admin/TenantUser', { params: { tenantId: tenantId.value, pageSize: 200 } }),
        request.get('/Admin/Role', { params: { pageSize: 200 } }),
      ]);
      const tenant = readRecord(tenantRes);
      tenantName.value = String(tenant.name ?? tenant.Name ?? '');
      managerId.value = Number(tenant.managerId ?? tenant.ManagerId ?? 0) || 0;
      members.value = readRecordList(memberRes).map(toMemberRow);
      roles.value = filterTenantRoles(readRecordList(roleRes), tenant.roleIds ?? tenant.RoleIds);
    } catch {
      members.value = [];
      ElMessage.error(t('common.loadFailed'));
    } finally {
      loading.value = false;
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
