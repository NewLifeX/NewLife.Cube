# 多语言词表一致性校验：键集合、占位符、格式说明符
#
# 用法：
#   pwsh -File check-locales.ps1                                      # 魔方默认目录（NewLife.Cube + NewLife.CubeNC）
#   pwsh -File check-locales.ps1 -LocaleDir NewLife.Cube\Locales -SourceDir NewLife.Cube,NewLife.CubeNC
#   pwsh -File check-locales.ps1 -LocaleDir NewLife.Cube\Locales -SkipOrphan   # 下游只想校验词表内部一致性
#   pwsh -File check-locales.ps1 -MetadataKeys NewLife.Cube\Locales\metadata-keys.json -MetadataSourceDir NewLife.Cube\Entity  # 元数据键允许部分语言缺失
#   pwsh -File check-locales.ps1 -MetadataKeys ... -RequireFullCoverage   # 元数据键也必须每种语言都有译文（魔方 CI 口径）
#   pwsh -File check-locales.ps1 -MetadataKeys ... -FullCoverageCultures "zh-Hant,de,fr" -CoverageBaseline NewLife.Cube\Locales\metadata-coverage-baseline.json
#       译文较全的语言强制 100% 覆盖；其余语言按基线棘轮，只拦新增缺口
#   pwsh -File check-locales.ps1 -MetadataKeys ... -UpdateCoverageBaseline ... -CoverageBaseline NewLife.Cube\Locales\metadata-coverage-baseline.json
#       重新生成覆盖基线（人工确认后执行）
#   pwsh -File check-locales.ps1 -CompareDir NewLife.Cube\Locales   # 校验两份词表里的共享键（shared-keys.json）译文一致
param(
    # 空表示按 SourceDir 自动匹配：每个源码目录用自己的 <Dir>\Locales
    [String]$LocaleDir = "",
    [String]$Baseline = "zh-Hans.yml",
    [String[]]$SourceDir = @("NewLife.Cube", "NewLife.CubeNC"),
    # 元数据键清单，允许部分语言缺失（缺失回退源文），并免于孤儿键检查
    [String]$MetadataKeys,
    # 从生成实体/控制器的 [DisplayName]/[Description] 特性中收集元数据键
    [String[]]$MetadataSourceDir = @(),
    [Switch]$SkipOrphan,
    [Switch]$Strict,
    # 元数据键不再允许部分语言缺失：每种语言都必须有译文，缺失即报错
    [Switch]$RequireFullCoverage,
    # 必须 100% 覆盖元数据键的语言（逗号或分号分隔），其余语言走覆盖基线棘轮
    [String]$FullCoverageCultures,
    # 覆盖基线：记录各语言当前允许缺失的元数据键，只允许减少不允许新增
    [String]$CoverageBaseline,
    # 按当前词表重新生成覆盖基线后退出
    [Switch]$UpdateCoverageBaseline,
    # 共享键一致性校验：与另一份词表目录对比 shared-keys.json 中键的译文
    [String]$CompareDir = "",
    # 共享键清单（默认仓库根 shared-keys.json）
    [String]$SharedKeys = "shared-keys.json"
)

$ErrorActionPreference = "Stop"

# pwsh -File 会把 "NewLife.Cube,NewLife.CubeNC" 当成单个参数，这里统一拆成多个目录
$SourceDir = @($SourceDir | ForEach-Object { $_ -split '[,;]' } | Where-Object { $_ })

$root = $PSScriptRoot

# 未显式指定 -LocaleDir 时按每个源码目录各自的 <Dir>\Locales 分别校验（两个工程各维护一份词表）
if (!$LocaleDir -and !$CompareDir) {
    $failed = $false
    foreach ($sub in $SourceDir) {
        $dirPath = if ([IO.Path]::IsPathRooted($sub)) { $sub } else { Join-Path $root $sub }
        $subDir = Join-Path $dirPath 'Locales'
        if (!(Test-Path -LiteralPath (Join-Path $subDir $Baseline))) { continue }

        # 子调用显式传参，避免 $args 自动变量与字符串数组展开的兼容问题
        $meta = Join-Path $subDir 'metadata-keys.json'
        $baselineFile = Join-Path $subDir 'metadata-coverage-baseline.json'
        $orphan = $SkipOrphan.IsPresent
        $strict = $Strict.IsPresent -or (Test-Path -LiteralPath (Join-Path $subDir 'identical.allow.json'))
        Write-Host "=== 校验 $subDir ===" -ForegroundColor Cyan
        $childArgs = @{
            LocaleDir = $subDir; Baseline = $Baseline; SourceDir = $sub; CompareDir = ""
        }
        if (Test-Path -LiteralPath $meta) {
            $childArgs.MetadataKeys = $meta
            $childArgs.MetadataSourceDir = $sub
            if (Test-Path -LiteralPath $baselineFile) {
                $childArgs.FullCoverageCultures = 'zh-Hant,de,fr'
                $childArgs.CoverageBaseline = $baselineFile
            }
        }
        if ($orphan) { $childArgs.SkipOrphan = $true }
        if ($strict) { $childArgs.Strict = $true }
        & $PSCommandPath @childArgs
        if ($LASTEXITCODE -ne 0) { $failed = $true }
    }
    if ($failed) { exit 1 }
    exit 0
}

$pattern = '^\s*"((?:[^"\\]|\\.)*)"\s*:\s*"((?:[^"\\]|\\.)*)"\s*$'
$placeholder = '\{(\d+)(?:,-?\d+)?(:[^}]*)?\}'

function Unescape-Yaml([string]$text) {
    # 与源生成器保持一致：还原 \\ \" \n \r \t \uXXXX
    # 用单次正则替换，避免 Replace 链把已还原的反斜杠再转义一遍（\\" 曾被还原成 \" 后又变成 \\"）
    return [regex]::Replace($text, '\\(u[0-9a-fA-F]{4}|.)', {
        param($m)
        $v = $m.Groups[1].Value
        if ($v.Length -eq 5) { return [string][char][Convert]::ToInt32($v.Substring(1), 16) }
        switch -CaseSensitive ($v) {
            'n' { return "`n" }
            'r' { return "`r" }
            't' { return "`t" }
            '\' { return '\' }
            '"' { return '"' }
            default { return $m.Value }
        }
    })
}

function Get-Placeholders([string]$text) {
    $set = [System.Collections.Generic.HashSet[int]]::new()
    foreach ($m in [regex]::Matches($text, $placeholder)) {
        [void]$set.Add([int]$m.Groups[1].Value)
    }
    return ,$set
}

function Get-PlaceholderSpecs([string]$text) {
    $map = @{}
    foreach ($m in [regex]::Matches($text, $placeholder)) {
        $index = [int]$m.Groups[1].Value
        if (!$map.ContainsKey($index)) { $map[$index] = $m.Groups[2].Value }
    }
    return $map
}

function Read-Locale([string]$path) {
    $entries = [ordered]@{}
    $errors = @()
    $lineNo = 0
    foreach ($line in Get-Content -LiteralPath $path -Encoding UTF8) {
        $lineNo++
        if ($line.Trim().Length -eq 0 -or $line.TrimStart().StartsWith("#")) { continue }
        $m = [regex]::Match($line, $pattern)
        if (!$m.Success) {
            $errors += "第 $lineNo 行格式非法：$line"
            continue
        }
        $key = Unescape-Yaml $m.Groups[1].Value
        if ($entries.Contains($key)) {
            $errors += "第 $lineNo 行键重复：$key"
            continue
        }
        $entries[$key] = Unescape-Yaml $m.Groups[2].Value
    }
    return @{ Entries = $entries; Errors = $errors }
}


# 共享键一致性校验：两个工程共用多数源码，共享键的译文分叉后另一版会静默回退英文。
if ($CompareDir) {
    # 本表：显式传入的 -LocaleDir（默认取第一个源码目录的 Locales），对比表：-CompareDir
    $baseLocaleSub = "NewLife.Cube\Locales"
    if (!$LocaleDir) { $LocaleDir = $baseLocaleSub }
    $selfDir = if ([IO.Path]::IsPathRooted($LocaleDir)) { $LocaleDir } else { Join-Path $root $LocaleDir }
    $otherDir = if ([IO.Path]::IsPathRooted($CompareDir)) { $CompareDir } else { Join-Path $root $CompareDir }
    if ((Resolve-Path -LiteralPath $selfDir).Path -eq (Resolve-Path -LiteralPath $otherDir).Path) {
        Write-Host "共享键一致性校验：本表与对比表相同（$selfDir），跳过" -ForegroundColor DarkGray
        exit 0
    }
    $sharedPath = if ([IO.Path]::IsPathRooted($SharedKeys)) { $SharedKeys } else { Join-Path $root $SharedKeys }
    if (!(Test-Path -LiteralPath $sharedPath)) {
        Write-Host "未找到共享键清单：$sharedPath（可运行 analyze-locale-ownership.ps1 -Write 生成）" -ForegroundColor Red
        exit 1
    }
    $sharedList = @(Get-Content -LiteralPath $sharedPath -Raw -Encoding UTF8 | ConvertFrom-Json)
    $errors = @()
    foreach ($file in Get-ChildItem $selfDir -Filter *.yml | Sort-Object Name) {
        $other = Join-Path $otherDir $file.Name
        if (!(Test-Path -LiteralPath $other)) { $errors += "$($file.Name): 另一份词表缺少该语言文件"; continue }

        $left = Read-Locale $file.FullName
        $right = Read-Locale $other
        # 共享键只校验译文一致：任一侧缺失不在此处报错，缺失由各工程自己的 -Strict 校验覆盖
        foreach ($key in $sharedList) {
            $hasLeft = $left.Entries.Contains($key)
            $hasRight = $right.Entries.Contains($key)
            if (!$hasLeft -or !$hasRight) { continue }
            if ($left.Entries[$key] -cne $right.Entries[$key]) {
                $errors += "$($file.Name): 共享键译文不一致 → $key`n    本表：$($left.Entries[$key])`n    对方：$($right.Entries[$key])"
            }
        }
    }
    foreach ($e in $errors) { Write-Host $e -ForegroundColor Red }
    if ($errors.Count -gt 0) {
        Write-Host ("共享键一致性校验未通过：{0} 处差异，共享键 {1} 条" -f $errors.Count, $sharedList.Count) -ForegroundColor Red
        exit 1
    }
    Write-Host ("共享键一致性校验通过：{0} 个语言文件，{1} 条共享键" -f (Get-ChildItem $selfDir -Filter *.yml).Count, $sharedList.Count) -ForegroundColor Green
    exit 0
}

# 显式指定词表目录（未通过默认双工程分支进入时）
$localeDir = if ([IO.Path]::IsPathRooted($LocaleDir)) { $LocaleDir } else { Join-Path $root $LocaleDir }
if (!(Test-Path $localeDir)) {
    Write-Host "未找到语言目录：$localeDir" -ForegroundColor Red
    exit 1
}

$referencePath = Join-Path $localeDir $Baseline
if (!(Test-Path -LiteralPath $referencePath)) {
    Write-Host "未找到基准语言文件：$referencePath" -ForegroundColor Red
    exit 1
}
$reference = Read-Locale $referencePath
$allErrors = @($reference.Errors | ForEach-Object { "$($Baseline): $_" })
$allWarnings = @()

# 元数据键：来自显式清单或实体/控制器特性。允许部分语言缺失，并免于孤儿键检查
$metadataKeySet = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
if ($MetadataKeys) {
    $metaPath = if ([IO.Path]::IsPathRooted($MetadataKeys)) { $MetadataKeys } else { Join-Path $root $MetadataKeys }
    if (!(Test-Path -LiteralPath $metaPath)) {
        Write-Host "未找到元数据键清单：$metaPath" -ForegroundColor Red
        exit 1
    }
    $metaJson = Get-Content -LiteralPath $metaPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($metaJson -is [array]) { $metaItems = $metaJson }
    elseif ($null -ne $metaJson.keys) { $metaItems = $metaJson.keys }
    else { $metaItems = @() }
    foreach ($item in @($metaItems)) { if ($item) { [void]$metadataKeySet.Add([String]$item) } }
}
# 运行期组合键：菜单规范键 menu:<类型全名>、字段键 field:<...> 由类型全名拼出，源码中没有字面量，
# 按元数据键口径处理——免于孤儿检查，非强制覆盖语言允许缺失（运行期回退源文/英文）
$runtimeKeySet = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
$runtimeKeyPrefixes = @("menu:", "entity:", "field:")
foreach ($key in @($reference.Entries.Keys)) {
    foreach ($prefix in $runtimeKeyPrefixes) {
        if ($key.StartsWith($prefix, [StringComparison]::Ordinal)) {
            [void]$runtimeKeySet.Add($key)
            [void]$metadataKeySet.Add($key)
            break
        }
    }
}

# 强制 100% 覆盖的语言（逗号或分号分隔）
$fullCoverageSet = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
foreach ($item in @($FullCoverageCultures | ForEach-Object { $_ -split '[,;]' } | Where-Object { $_ })) {
    [void]$fullCoverageSet.Add($item.Trim())
}

# 覆盖基线：其余语言的元数据缺口只允许减少，不允许新增
$baselineCommon = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
$baselinePerLang = @{}
$baselinePath = $null
if ($CoverageBaseline) {
    $baselinePath = if ([IO.Path]::IsPathRooted($CoverageBaseline)) { $CoverageBaseline } else { Join-Path $root $CoverageBaseline }
    if ($UpdateCoverageBaseline) {
        # 重新生成基线：统计各语言缺失的元数据键，公共缺口合并存放，避免文件膨胀
        $missingByLang = @{}
        $langs = @()
        foreach ($file in Get-ChildItem $localeDir -Filter *.yml | Sort-Object Name) {
            $lang = [IO.Path]::GetFileNameWithoutExtension($file.Name)
            if ($file.Name -eq $Baseline -or $lang -eq "en" -or $fullCoverageSet.Contains($lang)) { continue }

            $locale = Read-Locale $file.FullName
            $missing = @($metadataKeySet | Where-Object { !$locale.Entries.Contains($_) })
            $missingByLang[$lang] = $missing
            $langs += $lang
        }

        $common = $null
        foreach ($lang in $langs) {
            $set = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
            foreach ($k in $missingByLang[$lang]) { [void]$set.Add($k) }
            if ($null -eq $common) { $common = $set } else { $common.IntersectWith($set) }
        }
        if ($null -eq $common) { $common = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal) }

        $perLang = [ordered]@{}
        foreach ($lang in $langs) {
            $rest = @($missingByLang[$lang] | Where-Object { !$common.Contains($_) } | Sort-Object)
            $perLang[$lang] = $rest
        }
        $doc = [ordered]@{
            '_comment'    = '元数据词表覆盖基线：记录各语言当前允许缺失的键，只允许减少不允许新增。公共缺口放 common，个别语言额外缺口放 perLanguage。'
            'generatedAt' = (Get-Date -Format 'yyyy-MM-dd')
            'common'      = @($common | Sort-Object)
            'perLanguage' = $perLang
        }
        $dir2 = Split-Path -Parent $baselinePath
        if ($dir2 -and !(Test-Path -LiteralPath $dir2)) { New-Item -ItemType Directory -Path $dir2 | Out-Null }
        $doc | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $baselinePath -Encoding UTF8
        Write-Host "已生成覆盖基线：$baselinePath（公共缺口 $($common.Count) 条）" -ForegroundColor Green
        exit 0
    }
    if (!(Test-Path -LiteralPath $baselinePath)) {
        Write-Host "未找到覆盖基线：$baselinePath（可先用 -UpdateCoverageBaseline 生成）" -ForegroundColor Red
        exit 1
    }
    $baselineJson = Get-Content -LiteralPath $baselinePath -Raw -Encoding UTF8 | ConvertFrom-Json
    foreach ($item in @($baselineJson.common)) { if ($item) { [void]$baselineCommon.Add([String]$item) } }
    if ($null -ne $baselineJson.perLanguage) {
        foreach ($p in $baselineJson.perLanguage.PSObject.Properties) {
            $set = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
            foreach ($v in @($p.Value)) { if ($v) { [void]$set.Add([String]$v) } }
            $baselinePerLang[$p.Name] = $set
        }
    }
}

foreach ($file in Get-ChildItem $localeDir -Filter *.yml | Sort-Object Name) {
    if ($file.Name -eq $Baseline) { continue }
    $lang = [IO.Path]::GetFileNameWithoutExtension($file.Name)
    $locale = Read-Locale $file.FullName
    foreach ($e in $locale.Errors) { $allErrors += "$($file.Name): $e" }

    # 必查键 = 基准键 ∪ 元数据键。基准键任何语言都必须有；元数据键按覆盖策略判定
    # 中文源文键（实体/枚举/菜单等以中文为 key）可能只在 zh-Hans 出现，其他语言缺失时回退中文源文即正确，
    # 不算缺口。只有英文源文键才必须每种语言都有译文。
    $cjkKeyRx = [regex]'[\u4E00-\u9FFF]'
    $fullCoverage = $RequireFullCoverage -or $fullCoverageSet.Contains($lang)
    foreach ($key in $requiredKeys) {
        # en 是源文语言，允许只提供元数据译文，其余消息回退英文源文
        if ($lang -eq "en") { continue }
        if ($locale.Entries.Contains($key)) { continue }
        if ($cjkKeyRx.IsMatch($key)) { continue }

        $isMeta = $metadataKeySet.Contains($key)
        if (!$isMeta) {
            $allErrors += "$($file.Name): 缺少键 $key"
            continue
        }

        # 元数据键：强制覆盖的语言缺失即报错；其余语言按基线棘轮，只拦新增缺口
        if ($fullCoverage) {
            $allErrors += "$($file.Name): 缺少元数据译文 $key"
            continue
        }
        # 运行期组合键：非强制覆盖语言允许缺失，不参与覆盖基线棘轮
        if ($runtimeKeySet.Contains($key)) { continue }
        if ($baselinePath) {
            $allowed = $baselineCommon.Contains($key) -or ($baselinePerLang.ContainsKey($lang) -and $baselinePerLang[$lang].Contains($key))
            if (!$allowed) { $allErrors += "$($file.Name): 新增元数据缺口 $key" }
        }
    }
    foreach ($key in $locale.Entries.Keys) {
        if (!$reference.Entries.Contains($key)) {
            # 元数据键允许只出现在部分语言；但仍需校验占位符
            if ($metadataKeySet.Contains($key)) {
                $value = $locale.Entries[$key]
                $expected = Get-Placeholders $key
                $actual = Get-Placeholders $value
                if (!$expected.SetEquals($actual)) { $allErrors += "$($file.Name): 占位符不一致 → $key" }
                continue
            }
            $allErrors += "$($file.Name): 多余键 $key"
            continue
        }

        $value = $locale.Entries[$key]
        $expected = Get-Placeholders $key
        $actual = Get-Placeholders $value
        if (!$expected.SetEquals($actual)) {
            $allErrors += "$($file.Name): 占位符不一致 → $key"
            continue
        }

        # 格式说明符只在译文保留该占位符时比对，缺失时仅告警
        $enSpecs = Get-PlaceholderSpecs $key
        $trSpecs = Get-PlaceholderSpecs $value
        foreach ($index in $enSpecs.Keys) {
            if ($trSpecs.ContainsKey($index) -and $trSpecs[$index] -ne $enSpecs[$index]) {
                $allWarnings += "$($file.Name): 格式说明符不一致 → $key"
                break
            }
        }
    }
}

# 英文词表：英文源文 key 必须给出英文译文，否则 en 表会从 zh-Hans.yml 合入中文、英文界面回退中文（2026-10-22）
# en 是源文语言，不参与上面的「缺少键」校验，但本表的词条必须是英文。
# 说明：基线 zh-Hans.yml 的键是源文本，英文源文键在基准表里的值就是中文译文，英文界面查 en 表时才需要英文值；
# 中文源文的元数据（实体/菜单/字段显示名）另有覆盖率提示，见下方「英文元数据覆盖率」。
$enFile = Join-Path $localeDir "en.yml"
if (Test-Path -LiteralPath $enFile) {
    $enLocale = Read-Locale $enFile
    foreach ($e in $enLocale.Errors) { $allErrors += "en.yml: $e" }

    $cnRegex = '[\u4e00-\u9fa5]'
    foreach ($key in $enLocale.Entries.Keys) {
        # 元数据键（实体/菜单/字段的显示名）直接决定英文界面文案，值不能用中文（2026-12-11）
        $value = $enLocale.Entries[$key]
        if ($metadataKeySet.Contains($key) -and $value -match $cnRegex) { $allErrors += "en.yml: 中文键缺少英文译文 → $key" }

        # 英文源文键（对照基准表：键在、值不在）的 en 译文必须是英文，否则 en 表合入中文
        if ($key -match $cnRegex -or !$reference.Entries.Contains($key) -or $reference.Entries.Contains($value)) { continue }
        if ($value -match $cnRegex) { $allErrors += "en.yml: 英文源文缺少英文译文 → $key" }
    }
    foreach ($key in $enLocale.Entries.Keys) {
        $expected = Get-Placeholders $key
        $actual = Get-Placeholders $enLocale.Entries[$key]
        if (!$expected.SetEquals($actual)) { $allErrors += "en.yml: 占位符不一致 → $key" }
    }

    # 覆盖率提示：元数据清单中的中文键是否都补了英文
    if ($metadataKeySet.Count -gt 0) {
        $cnMeta = @($metadataKeySet | Where-Object { $_ -match $cnRegex })
        if ($cnMeta.Count -gt 0) {
            $missing = @($cnMeta | Where-Object {
                !$enLocale.Entries.Contains($_) -or ($enLocale.Entries[$_] -match $cnRegex)
            })
            Write-Host "英文元数据覆盖率：$($cnMeta.Count - $missing.Count) / $($cnMeta.Count)" -ForegroundColor Cyan
            if ($missing.Count -gt 0) {
                $allWarnings += "en.yml: $($missing.Count) 个中文元数据键缺少英文译文（英文界面将回退中文）"
                foreach ($m in ($missing | Select-Object -First 10)) { $allWarnings += "  缺译文：$m" }
            }
        }
    }
}

# 严格模式：译文不得与英文源文完全相同（值等于键即视为未翻译），
# 同形词（如德语 Status、荷兰语 Systeem）在 Locales/identical.allow.json 中按语言登记后放行。
if ($Strict) {
    $allow = @{}
    if (!$allowPath) { $allowPath = Join-Path $localeDir 'identical.allow.json' }
    if (Test-Path -LiteralPath $allowPath) {
        $allowJson = Get-Content -LiteralPath $allowPath -Raw -Encoding UTF8 | ConvertFrom-Json
        foreach ($p in $allowJson.PSObject.Properties) {
            $set = [System.Collections.Generic.HashSet[String]]::new([StringComparer]::Ordinal)
            foreach ($v in @($p.Value)) { [void]$set.Add([String]$v) }
            $allow[$p.Name] = $set
        }
    }

    foreach ($file in Get-ChildItem $localeDir -Filter *.yml | Sort-Object Name) {
        $lang = [IO.Path]::GetFileNameWithoutExtension($file.Name)
        if ($lang -eq [IO.Path]::GetFileNameWithoutExtension($Baseline) -or $lang -eq "en") { continue }

        $locale = Read-Locale $file.FullName
        $allowed = $null
        if ($allow.ContainsKey($lang)) { $allowed = $allow[$lang] }
        $count = 0
        foreach ($key in $locale.Entries.Keys) {
            if ($locale.Entries[$key] -cne $key) { continue }
            if ($null -ne $allowed -and $allowed.Contains($key)) { continue }
            $allErrors += "$($file.Name): 未翻译（值等于英文源文）→ $key"
            if ($count++ -ge 20) { $allErrors += "$($file.Name): 未翻译条目过多，仅列出前 20 条"; break }
        }
    }
}

# 孤儿键：基准表中的键在源码里完全找不到（改文案后遗留的死条目）
if (!$SkipOrphan) {
    $sourceDirs = @($SourceDir | Where-Object { $_ } | ForEach-Object {
        if ([IO.Path]::IsPathRooted($_)) { $_ } else { Join-Path $root $_ }
    } | Where-Object { $_ -and (Test-Path -LiteralPath $_) })

    # 视图里的 L.T("...") 同样会命中词表，孤儿键检测必须把 .cshtml 也算进来（2026-10-20）
    # 程序集元数据（AssemblyTitle/Description）与 PackageDescription 是单值，按 Core 规范以英文源文入表（2026-10-21）
    $sourceText = ($sourceDirs | ForEach-Object { Get-ChildItem $_ -Recurse -File | Where-Object { $_.Extension -in '.cs', '.cshtml', '.csproj' } } |
        Where-Object { $_.FullName -notmatch '\\(obj|bin|Locales)\\' } |
        ForEach-Object { [IO.File]::ReadAllText($_.FullName) }) -join "`n"

    # 工程目录内通过 <Compile Include> 链接的共享源码同样属于本工程的生效源码；
    # 按工程分别扫描时并入 sourceText，避免其文案被误判为孤儿键。
    foreach ($sdDir in $sourceDirs) {
        $proj = Get-ChildItem $sdDir -Filter *.csproj -File | Select-Object -First 1
        if (!$proj) { continue }
        $projDir = Split-Path -Parent $proj.FullName
        $csprojText = [IO.File]::ReadAllText($proj.FullName)
        # 只取 <Compile Include="...">，其它 Include（None/Content/AdditionalFiles 等）不算源码
        foreach ($m in [regex]::Matches($csprojText, '<Compile\s+Include="((?:\.\.[\\/])?[^"]+)"')) {
            $rel = $m.Groups[1].Value.Replace('/', '\')
            $files = if ($rel.Contains('*')) {
                $fullDir = Join-Path $projDir (Split-Path -Parent $rel)
                if (Test-Path -LiteralPath $fullDir) { @(Get-ChildItem -LiteralPath $fullDir -Filter (Split-Path -Leaf $rel) -File) } else { @() }
            }
            else {
                $full = Join-Path $projDir $rel
                if (Test-Path -LiteralPath $full) { @(Get-Item -LiteralPath $full) } else { @() }
            }
            foreach ($f in $files) {
                if ($f.Extension -in '.cs', '.cshtml') { $sourceText += "`n" + [IO.File]::ReadAllText($f.FullName) }
            }
        }
    }

    # 两个工程共用大量视图与源码，兄弟工程里出现的文案同样属于本工程的生效源文，
    # 否则一方独有的 .cshtml/.cs 文案会被误判为孤儿键。
    foreach ($sib in Get-ChildItem $root -Directory | Where-Object { $_.Name -like 'NewLife.Cube*' }) {
        if ($sourceDirs | Where-Object { $_.TrimEnd('\') -eq $sib.FullName.TrimEnd('\') }) { continue }
        $sibFiles = Get-ChildItem $sib.FullName -Recurse -File |
            Where-Object { $_.Extension -in '.cs', '.cshtml', '.csproj' } |
            Where-Object { $_.FullName -notmatch '\\(obj|bin|Locales|node_modules)\\' }
        foreach ($f in $sibFiles) { $sourceText += "`n" + [IO.File]::ReadAllText($f.FullName) }
    }
    # 统一换行，避免多行提示词因 CRLF 与 LF 差异被判为孤儿键
    $sourceText = $sourceText.Replace("`r`n", "`n")
    # 去掉行首缩进与 C# 字符串拼接/引号，逐行 trim 后源码与键的换行位置才能对齐
    $flatSource = (($sourceText -split "`n") | ForEach-Object { $_.Trim() -replace '^\+\s*', '' -replace '^@"', '' -replace '^"', '' -replace '",?$', '' -replace '^;', '' }) -join "`n"

    $orphans = [System.Collections.Generic.List[string]]::new()
    foreach ($key in $reference.Entries.Keys) {
        if ($metadataKeySet.Contains($key)) { continue }
        # 中文源文键以 zh-Hans 为基准，不要求出现在英文源码字面量中
        if ($key -cmatch '[\u4E00-\u9FFF]') { continue }

        # 源码中的字面量形式：制表符写作 \t，引号写作 \"
        $escaped = $key.Replace('\', '\\').Replace('"', '\"').Replace("`t", '\t').Replace("`r", '\r').Replace("`n", '\n')
        # 多行文案（AI 提示词等）在 yml 里是单行转义串，源码里是逐行字面量，按行 trim 拼回后再比对
        $flatKey = ($key -split "`n" | ForEach-Object { $_.Trim() }) -join "`n"
        if ($sourceText.Contains($key) -or $sourceText.Contains($escaped) -or $flatSource.Contains($flatKey)) { continue }

        # 超长键是历史批量脚本把相邻词条合并后的脏数据，不是真实词条，单独告警
        if ($key.Length -gt 1000) { $allWarnings += "疑似合并产生的脏键（长度 $($key.Length)），请人工清理：$($key.Substring(0, 80))…"; continue }

        $orphans.Add($key)
    }
    foreach ($o in $orphans) {
        # 多行文案（AI 提示词）很长，日志里只显示开头，避免刷屏
        $shown = if ($o.Length -gt 300) { $o.Substring(0, 300) + " ...<len=$($o.Length)>" } else { $o }
        $allErrors += "孤儿键（源码中找不到）：$shown"
    }
}

$count = (Get-ChildItem $localeDir -Filter *.yml).Count
foreach ($e in $allErrors) { Write-Host $e -ForegroundColor Red }
foreach ($w in $allWarnings) { Write-Host $w -ForegroundColor Yellow }

if ($allErrors.Count -gt 0) {
    Write-Host "多语言词表校验未通过：$count 个语言，$($allErrors.Count) 个错误" -ForegroundColor Red
    exit 1
}

Write-Host "多语言词表校验通过：$count 个语言，基准 $($reference.Entries.Keys.Count) 条" -ForegroundColor Green
