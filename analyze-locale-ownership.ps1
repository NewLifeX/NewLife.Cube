# 按项目文件归属多语言键：某工程实际编译了哪些文件，那些文件里的待翻译键就属于该工程的语言包。
#
# 设计原则：
#   1. 词表不做「只留本工程键」的裁剪——大量译文来自 Core/星尘/XCode 等外部程序集的合并词表，
#      裁剪会把它们误判为孤儿；改为校验方向：本工程源码里的键必须在本工程词表（或 en.yml）里存在。
#   2. 两个工程各自维护一份 Locales；API 工程以 <Compile Include> 链接的 NC 共享源码，
#      其键同时属于两个工程，登记到 shared-keys.json，校验时两边都必须存在且译文一致。
#
# 用法：
#   pwsh -File analyze-locale-ownership.ps1        # 分析并打印摘要
#   pwsh -File analyze-locale-ownership.ps1 -Write # 写出两份 metadata-keys.json 与 shared-keys.json
param(
    [String]$Root = $PSScriptRoot,
    [String[]]$Project = @("NewLife.Cube", "NewLife.CubeNC"),
    [Switch]$Write
)

$ErrorActionPreference = "Stop"

# 待翻译键的提取规则：与 check-missing-keys.ps1 / collect-metadata-keys.ps1 保持一致
$callRx = '(?:^|[^\w.])(?:L\.T(?:Log)?|Localization\.Translate)\s*\(\s*(?:"((?:[^"\\]|\\.)*)"|@"((?:[^"]|"")*)")'
$attrRx = '\[(?:DisplayName|Description)\("((?:[^"\\]|\\.)*)"\)\]'
$propRx = '(?:DisplayName|Header|HeaderTitle)\s*=\s*"((?:[^"\\]|\\.)*)"'
# 开发期误写入代码的调试/工具输出，不是界面文案，不进入语言包（命中即跳过）
$junkRx = '^(?:\[fill_form invalid argument\]|\[CloseAccount\]|\[TenantBind\]|\[Security\]|\[L\.T|\[DisplayName|\[Description|\{(?:field|property)\})'

function Unescape([String]$text) {
    return $text.Replace('\"', '"').Replace('\\', '\').Replace('\n', "`n").Replace('\r', "`r").Replace('\t', "`t")
}

function Read-Project([String]$path) {
    $text = [IO.File]::ReadAllText($path)
    $inc = [regex]::Matches($text, '<Compile Include="([^"]+)"') | ForEach-Object { $_.Groups[1].Value }
    $rem = [regex]::Matches($text, '<Compile Remove="([^"]+)"') | ForEach-Object { $_.Groups[1].Value }
    # Model.xml 由 xcodetool 以 None/Content 引入，也常与工程同级：两种都收集
    $meta = [regex]::Matches($text, '<(?:None|Content) Include="([^"]+\.xml)"') | ForEach-Object { $_.Groups[1].Value }
    $local = Get-ChildItem $([IO.Path]::GetDirectoryName($path)) -Filter *.xml -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -ne 'xcodetool.exe' } | ForEach-Object Name
    if ($local) { $meta = @($meta) + @($local) }
    return @{ Include = @($inc); Remove = @($rem); Models = @($meta) }
}

# 对相对路径求绝对路径；支持通配符（*.cs）
function Resolve-Items([String]$baseDir, [String]$item) {
    $full = [IO.Path]::GetFullPath((Join-Path $baseDir $item))
    if ($full.Contains('*')) {
        $dir = [IO.Path]::GetDirectoryName($full)
        $file = [IO.Path]::GetFileName($full)
        if (Test-Path $dir) { return @(Get-ChildItem $dir -Filter $file -File | ForEach-Object FullName) }
        return @()
    }
    return @($full)
}

function Get-FileKeys([String]$file) {
    $keys = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
    if (!(Test-Path -LiteralPath $file)) { return ,$keys }
    $text = [IO.File]::ReadAllText($file)
    if ($file.EndsWith('.cs')) {
        # 去掉整行注释，避免注释掉的旧文案进入清单
        $text = (($text -split "`r?`n") | Where-Object { !$_.TrimStart().StartsWith('//') }) -join "`n"
    }
    foreach ($m in [regex]::Matches($text, $callRx)) {
        $k = if ($m.Groups[1].Success) { $m.Groups[1].Value } else { $m.Groups[2].Value.Replace('""', '"') }
        if ($k) { [void]$keys.Add((Unescape $k)) }
    }
    foreach ($rx in @($attrRx, $propRx)) {
        foreach ($m in [regex]::Matches($text, $rx)) {
            $k = Unescape $m.Groups[1].Value
            if ($k) { [void]$keys.Add($k) }
        }
    }
    return ,$keys
}

function Get-ModelKeys([String]$path) {
    $keys = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
    if (!(Test-Path -LiteralPath $path)) { return ,$keys }
    $xml = [xml](Get-Content -LiteralPath $path -Raw -Encoding UTF8)
    foreach ($table in $xml.SelectNodes("//*[local-name()='Table']")) {
        $v = [String]$table.Description
        if (![String]::IsNullOrWhiteSpace($v)) { [void]$keys.Add($v.Trim()) }
        foreach ($column in $table.SelectNodes(".//*[local-name()='Column']")) {
            $v = [String]$column.Description
            if (![String]::IsNullOrWhiteSpace($v)) { [void]$keys.Add($v.Trim()) }
        }
    }
    return ,$keys
}

$results = [ordered]@{}
foreach ($name in $Project) {
    $projPath = Join-Path (Join-Path $Root $name) "$name.csproj"
    if (!(Test-Path $projPath)) {
        Write-Host "未找到工程文件：$projPath" -ForegroundColor Red
        exit 1
    }
    $proj = Read-Project $projPath
    $projDir = Join-Path $Root $name

    # 默认 glob：工程目录下全部 .cs/.cshtml（与 SDK 默认 Include 一致），排除 obj/bin
    $files = @(Get-ChildItem $projDir -Recurse -File -Include *.cs, *.cshtml |
        Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' } | ForEach-Object FullName)

    # 显式 Include（跨工程链接源码）
    foreach ($inc in $proj.Include) {
        foreach ($f in (Resolve-Items $projDir $inc)) {
            if ($f -match '\\(obj|bin)\\' -or !$f.EndsWith('.cs')) { continue }
            $files += $f
        }
    }

    # Compile Remove
    $removed = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($rem in $proj.Remove) {
        foreach ($f in (Resolve-Items $projDir $rem)) { [void]$removed.Add([IO.Path]::GetFullPath($f)) }
    }

    $keys = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
    $fileKeys = [System.Collections.Generic.Dictionary[String, Object]]::new([StringComparer]::Ordinal)
    foreach ($file in ($files | Sort-Object -Unique)) {
        if ($removed.Contains([IO.Path]::GetFullPath($file))) { continue }
        $ks = Get-FileKeys $file
        $fileKeys[$file] = $ks
        foreach ($k in $ks) { [void]$keys.Add($k) }
    }

    # 模型文件（Model.xml）：与生成实体同属元数据
    $modelKeys = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
    foreach ($m in $proj.Models) {
        foreach ($f in (Resolve-Items $projDir $m)) {
            if (!$f.EndsWith('.xml')) { continue }
            foreach ($k in (Get-ModelKeys $f)) { [void]$modelKeys.Add($k) }
        }
    }

    $results[$name] = @{
        Project  = $projPath
        Files    = @($files | Sort-Object -Unique)
        FileKeys = $fileKeys
        Keys     = $keys
        Models   = $modelKeys
    }
}

# 共享键：两个工程生效文件集的交集所贡献的键（跨工程链接的源码必须两边同时维护译文）
$shared = $null
foreach ($name in $Project) {
    $item = $results[$name]
    $set = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
    foreach ($kv in $item.FileKeys.GetEnumerator()) {
        if ($kv.Key -notmatch '\\(NewLife\.Cube|NewLife\.CubeNC)\\') { continue }
        $owner = $Matches[1]
        $other = if ($owner -eq 'NewLife.Cube') { 'NewLife.CubeNC' } else { 'NewLife.Cube' }
        if ($results.Contains($other) -and $results[$other].FileKeys.ContainsKey($kv.Key)) {
            foreach ($k in $kv.Value) { if ($k -notmatch $junkRx) { [void]$set.Add($k) } }
        }
    }
    if ($null -eq $shared) { $shared = $set } else { $shared.IntersectWith($set) }
}
if ($null -eq $shared) { $shared = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal) }

foreach ($name in $Project) {
    $item = $results[$name]
    Write-Host ("{0}: 生效文件 {1} 个，源码键 {2} 个，模型键 {3} 个" -f $name, $item.Files.Count, $item.Keys.Count, $item.Models.Count) -ForegroundColor Cyan
}
Write-Host ("共享源码键（两工程都需要）: {0} 个" -f $shared.Count) -ForegroundColor Cyan

if ($Write) {
    foreach ($name in $Project) {
        $item = $results[$name]
        $dir = Join-Path (Join-Path $Root $name) 'Locales'
        if (!(Test-Path $dir)) { [void][IO.Directory]::CreateDirectory($dir) }

        # 元数据键清单：与 collect-metadata-keys.ps1 同口径（含 metadata-extra.json 补充清单）
        $metaSet = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
        # 源码里 L.T 使用的英文消息不是元数据：它们必须全量覆盖，按普通键校验；元数据层只放特性/属性/模型/补充清单
        # （英文消息已由 check-missing-keys.ps1 逐工程守护）
        foreach ($k in $item.Models) { [void]$metaSet.Add($k) }
        # 源码里的 [DisplayName]/[Description]/DisplayName=/Header= 与 L.T 字面量键同属界面文案，
        # 统一由源码键集守护；元数据清单只放模型（Model.xml/实体）与补充清单，避免把消息误当元数据跳过全量覆盖。
        $extraPath = Join-Path $dir 'metadata-extra.json'
        if (Test-Path $extraPath) {
            $extra = Get-Content -LiteralPath $extraPath -Raw -Encoding UTF8 | ConvertFrom-Json
            foreach ($e in @($extra)) {
                $key = if ($e -is [String]) { $e } elseif ($e.key) { $e.key } else { $null }
                if ($key) { [void]$metaSet.Add([String]$key) }
            }
        }
        $metaList = @($metaSet | Sort-Object)
        ConvertTo-Json -InputObject $metaList -Depth 2 | Set-Content -LiteralPath (Join-Path $dir 'metadata-keys.json') -Encoding UTF8
        Write-Host ("已写出 {0}\Locales\metadata-keys.json：{1} 条" -f $name, $metaList.Count) -ForegroundColor Green
    }

    $sharedList = @($shared | Sort-Object)
    ConvertTo-Json -InputObject $sharedList -Depth 2 | Set-Content -LiteralPath (Join-Path $Root 'shared-keys.json') -Encoding UTF8
    Write-Host ("已写出 shared-keys.json：{0} 条" -f $sharedList.Count) -ForegroundColor Green
}
