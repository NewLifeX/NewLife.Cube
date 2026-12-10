/**
 * 登录页租户提示：对齐 WebAPI /Auth/LoginConfig 契约
 *
 * 只在开启多租户且 loginShowTenant 时渲染；开启 loginTenantSwitch 时提供下拉。
 * 切换租户属于服务端点击（?tenant=），前端只负责把下拉变化变成一次导航（保持登录前不切换登录态）。
 * 非法租户由服务端给出提示，本脚本不做静默回退。
 */
(function () {
  'use strict';

  var select = document.querySelector('[data-role="login-tenant-switch"]');
  if (!select) return;

  select.addEventListener('change', function () {
    var code = (select.value || '').trim();
    if (!code) return;

    var url = new URL(window.location.href);
    // 登录链接可带 ?tenant=编号|编码|名称，这里统一写编码
    url.searchParams.set('tenant', code);
    window.location.href = url.toString();
  });
})();
