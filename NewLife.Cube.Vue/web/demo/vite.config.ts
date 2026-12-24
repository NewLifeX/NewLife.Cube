import { fileURLToPath, URL } from 'node:url';
import { defineConfig, type Plugin, type PluginOption } from 'vite';
import vue from '@vitejs/plugin-vue';
import vueJsx from '@vitejs/plugin-vue-jsx';
import cubeFront from '@newlifex/cube-vue/core/plugin';

function dayjsRuntime(): Plugin {
  const dayjsRoot = fileURLToPath(new URL('./node_modules/dayjs', import.meta.url));
  return {
    name: 'demo-dayjs-runtime',
    enforce: 'pre',
    resolveId(id) {
      const plugin = id.match(/^dayjs\/plugin\/(.*)\.js$/);
      return plugin ? `${dayjsRoot}/esm/plugin/${plugin[1]}/index.js` : undefined;
    },
  };
}

export default defineConfig(() => {
  return {
    plugins: [vue(), vueJsx(), dayjsRuntime(), cubeFront() as unknown as PluginOption, { name: 'demo-disable-cube-dep-prebundle', configResolved: (config) => { config.optimizeDeps.disabled = true; config.optimizeDeps.include = []; } }],
    resolve: {
      alias: [
        { find: '@newlifex/cube-vue', replacement: fileURLToPath(new URL('../', import.meta.url)) },
        { find: '@', replacement: fileURLToPath(new URL('./src', import.meta.url)) },
        { find: /^dayjs$/, replacement: fileURLToPath(new URL('./node_modules/dayjs/esm/index.js', import.meta.url)) },
        { find: /^qs$/, replacement: fileURLToPath(new URL('./src/qs-runtime.ts', import.meta.url)) },
        { find: /^lodash$/, replacement: fileURLToPath(new URL('./src/lodash-runtime.ts', import.meta.url)) },
      ],
    },
    server: {
      host: '127.0.0.1',
      port: 5190,
    },
    build: {
      outDir: 'dist',
      target: 'es2022',
      sourcemap: true,
    },
  };
});
