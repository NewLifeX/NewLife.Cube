# 校验源码里 L.T / L.TLog / Localization.Translate 的字面量键都有中文译文
# 规则：含中文字符的键视为「源文元数据」（实体/枚举/菜单等以中文源文为 key），豁免；
#       英文源文键必须在基准词表（默认 zh-Hans.yml）中存在，否则中文界面会回退英文。
#
# 两个工程各自维护 Locales：某个源码目录只校验它自己那份词表。
#   默认全量：NewLife.Cube（含链接的 NC 共享源码）→ NewLife.Cube/Locales
#             NewLife.CubeNC → NewLife.CubeNC/Locales
#
# 用法：
#   pwsh -File check-missing-keys.ps1                      # 两个工程分别校验，任一失败退出码 1
#   pwsh -File check-missing-keys.ps1 -List                # 只盘点缺失键，不失败
#   pwsh -File check-missing-keys.ps1 -Dir NewLife.CubeNC -LocaleDir NewLife.CubeNC/Locales
param(
    [String]$Root = $PSScriptRoot,
    [String[]]$Dir = @("NewLife.Cube", "NewLife.CubeNC"),
    # 未显式指定 -LocaleDir 时按扫描目录自动匹配：<ScanDir>/Locales
    [String]$LocaleDir = "",
    [String]$Baseline = "zh-Hans.yml",
    [Switch]$List
)

$ErrorActionPreference = "Stop"

function Resolve-Path2([String]$path) {
    if ([IO.Path]::IsPathRooted($path)) { return $path }
    return Join-Path $Root $path
}

# 汇总一次盘点结果，便于多个目录分别校验后统一报告
$allMissing = [System.Collections.Generic.List[Object]]::new()
$allChecked = 0
$allDynamic = 0
$scanDirs = $Dir | ForEach-Object { $_ -split '[,;]' } | Where-Object { $_ }

foreach ($scanItem in $scanDirs) {
    $scanPath = Resolve-Path2 $scanItem
    if (!(Test-Path -LiteralPath $scanPath)) { continue }

    # 未显式指定时按源码目录自动匹配：<Dir>/Locales（两个工程各自维护一份词表）
$localeDir = Join-Path $scanPath 'Locales'; if ($LocaleDir) { $localeDir = Resolve-Path2 $LocaleDir }
    $localePath = Join-Path $localeDir $Baseline
    if (!(Test-Path -LiteralPath $localePath)) {
        Write-Host "未找到基准词表：$localePath（扫描 $scanItem）" -ForegroundColor Red
        $allMissing.Add([pscustomobject]@{ File = $scanItem; Line = 0; Key = "缺少词表目录 $localeDir" })
        continue
    }

    # 基准词表的键集合
    $lineRx = '^\s*"((?:[^"\\]|\\.)*)"\s*:\s*"((?:[^"\\]|\\.)*)"\s*$'
    $keys = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
    foreach ($line in [IO.File]::ReadAllLines($localePath, [Text.Encoding]::UTF8)) {
        $m = [regex]::Match($line, $lineRx)
        if ($m.Success) { [void]$keys.Add($m.Groups[1].Value) }
    }

    # 放行清单：确认不需要面向用户翻译的键（如 AI 工具提示词）
    $allow = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
    $allowPath = Join-Path $localeDir 'missing-keys.allow.json'
    if (Test-Path -LiteralPath $allowPath) {
        $json = Get-Content -LiteralPath $allowPath -Raw -Encoding UTF8 | ConvertFrom-Json
        foreach ($item in @($json.keys)) { if ($item) { [void]$allow.Add([String]$item) } }
    }

    # 待扫描文件：该源码目录全部 .cs/.cshtml；NewLife.Cube 额外加上 csproj 链接的 NC 共享源码
    $files = @()
    $files += Get-ChildItem $scanPath -Recurse -File |
        Where-Object { $_.Extension -in '.cs', '.cshtml' } |
        Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' }
    $linkProject = Join-Path $scanPath 'NewLife.Cube.csproj'
    if (Test-Path -LiteralPath $linkProject) {
        $csproj = [IO.File]::ReadAllText($linkProject)
        $linkRoot = Resolve-Path2 'NewLife.CubeNC'
        foreach ($m in [regex]::Matches($csproj, 'Include="\.\.\\NewLife\.CubeNC\\([^"]+)"')) {
            $linked = Join-Path $linkRoot $m.Groups[1].Value.Replace('\', '/')
            if ((Test-Path -LiteralPath $linked) -and $linked.EndsWith('.cs')) { $files += Get-Item $linked }
        }
    }
    $files = $files | Sort-Object FullName -Unique

    # 字面量调用：L.T("...")、L.TLog("...")、Localization.Translate("...")，支持 @"..."
    $callRx = '(?:^|[^\w.])(?:L\.T(?:Log)?|Localization\.Translate)\s*\(\s*(?:"((?:[^"\\]|\\.)*)"|@"((?:[^"]|"")*)")'
    # 中文汉字与全角标点都视为「源文」键（实体/枚举/模板以中文源文为 key，回退中文本身即正确）
    $cjk = [regex]'[\u3000-\u303F\u4E00-\u9FFF\uFF00-\uFFEF]'

    $checked = 0
    foreach ($file in $files) {
        $lines2 = [IO.File]::ReadAllLines($file.FullName, [Text.Encoding]::UTF8)
        $rel = $file.FullName
        if ($rel.StartsWith($Root, [StringComparison]::OrdinalIgnoreCase)) { $rel = $rel.Substring($Root.Length).TrimStart('\', '/') }

        for ($i = 0; $i -lt $lines2.Count; $i++) {
            $text = $lines2[$i]
            if ($text.IndexOf('L.T') -lt 0 -and $text.IndexOf('Localization.Translate') -lt 0) { continue }

            foreach ($m in [regex]::Matches($text, $callRx)) {
                $key = if ($m.Groups[1].Success) { $m.Groups[1].Value } else { $m.Groups[2].Value.Replace('""', '"') }
                $key = $key.Replace('\"', '"').Replace('\\', '\').Replace('\n', "`n").Replace('\r', "`r").Replace('\t', "`t")
                if ($key -eq '') { $allDynamic++; continue }
                if ($cjk.IsMatch($key)) { continue }
                $checked++
                if (!$keys.Contains($key) -and !$allow.Contains($key)) { $allMissing.Add([pscustomobject]@{ File = $rel; Line = $i + 1; Key = $key }) }
            }

            # 变量/表达式作键：无法静态校验，单独计数
            if ($text -match '(?:L\.T(?:Log)?|Localization\.Translate)\s*\(\s*[^"\s\)]' -and $text -notmatch '(?:L\.T(?:Log)?|Localization\.Translate)\s*\(\s*[@"]') { $allDynamic++ }
        }
    }

    $allChecked += $checked
    Write-Host ("{0} => {1}：检查 {2} 处英文键" -f $scanItem, $localeDir, $checked) -ForegroundColor DarkGray
}

foreach ($m in $allMissing) {
    Write-Host ("{0}({1}): 缺少中文译文 → {2}" -f $m.File, $m.Line, $m.Key) -ForegroundColor Red
}

if ($List) {
    Write-Host ("盘点完成：检查 {0} 处英文键，缺失 {1} 处，动态键 {2} 处（未静态校验）" -f $allChecked, $allMissing.Count, $allDynamic) -ForegroundColor Yellow
    exit 0
}

if ($allMissing.Count -gt 0) {
    Write-Host ("英文源文键缺少中文译文：{0} 处。请在对应工程的 Locales/{1} 补中文译文。" -f $allMissing.Count, $Baseline) -ForegroundColor Red
    exit 1
}

Write-Host ("OK: {0} 处英文源文键均有中文译文（动态键 {1} 处未校验）。" -f $allChecked, $allDynamic) -ForegroundColor Green
