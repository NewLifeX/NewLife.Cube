import type { RouteRecordRaw } from 'vue-router';

const routes: RouteRecordRaw[] = [
  {
    path: '/Demo/LovCrossPage',
    name: 'demo-lov-cross-page',
    component: () => import('./views/Demo/LovCrossPage/index.vue'),
    meta: { title: 'Lov 跨页选择 Demo' },
  },
];

export default routes;
