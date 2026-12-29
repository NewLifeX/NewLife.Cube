const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');

const packageDir = path.resolve(__dirname, '..');
const contractsDir = path.join(packageDir, 'src', 'openapi', 'contracts');
const generatedDir = path.join(contractsDir, 'generated');

const mappings = [
  { source: 'UserCenter.json', target: 'Cube.json', typeName: 'Base.ts' },
  { source: 'UserCenter_admin.json', target: 'Cube_admin.json', typeName: 'Admin.ts' },
  { source: 'UserCenter_cube.json', target: 'Cube_cube.json', typeName: 'Cube.ts' },
];

const openapiTypescriptPackage = require.resolve('openapi-typescript/package.json');
const openapiTypescriptDir = path.dirname(openapiTypescriptPackage);
const openapiTypescriptCli = path.join(openapiTypescriptDir, 'bin', 'cli.js');

fs.mkdirSync(path.join(packageDir, 'src', 'openapi', 'generated'), { recursive: true });
fs.mkdirSync(contractsDir, { recursive: true });

const hasTempContracts = mappings.some((item) =>
  fs.existsSync(path.join(generatedDir, item.source)),
);

if (hasTempContracts) {
  for (const item of mappings) {
    const sourcePath = path.join(generatedDir, item.source);
    if (!fs.existsSync(sourcePath)) {
      throw new Error(`缺少临时契约：${path.relative(packageDir, sourcePath)}`);
    }

    fs.copyFileSync(sourcePath, path.join(contractsDir, item.target));
  }

  console.log('已从临时产物刷新契约快照并更新 Cube 名称。');
} else {
  console.log('未发现临时契约产物，继续使用现有正式快照生成类型。');
}

for (const item of mappings) {
  const contractPath = path.join(contractsDir, item.target);
  if (!fs.existsSync(contractPath)) {
    throw new Error(`正式契约不存在：${path.relative(packageDir, contractPath)}；请先重新构建 UserCenter`);
  }

  const typePath = path.join(packageDir, 'src', 'openapi', 'generated', item.typeName);
  const result = process.execPath
    ? spawnSync(
        process.execPath,
        [openapiTypescriptCli, contractPath, '-o', typePath],
        { cwd: packageDir, stdio: 'inherit' },
      )
    : { status: 1 };

  if (result.status !== 0) {
    process.exit(result.status || 1);
  }
}
