param(
    [Parameter(Mandatory = $true)]
    [string]$LocalesPath,

    [Parameter(Mandatory = $true)]
    [string]$AuthoritativeSource
)

$ErrorActionPreference = 'Stop'

function Test-PathWithinDirectory {
    param(
        [string]$CandidatePath,
        [string]$ParentPath
    )

    $relativePath = [System.IO.Path]::GetRelativePath($ParentPath, $CandidatePath)
    if ($relativePath -eq '.') {
        return $true
    }

    $parentPrefixes = @(
        '..' + [System.IO.Path]::DirectorySeparatorChar,
        '..' + [System.IO.Path]::AltDirectorySeparatorChar
    )

    foreach ($prefix in $parentPrefixes) {
        if ($relativePath.StartsWith($prefix, [System.StringComparison]::Ordinal)) {
            return $false
        }
    }

    return $relativePath -ne '..'
}

function Test-PathContainsReparsePoint {
    param(
        [string]$CandidatePath,
        [string]$ParentPath
    )

    $relativePath = [System.IO.Path]::GetRelativePath($ParentPath, $CandidatePath)
    if ($relativePath -eq '.') {
        return $false
    }

    $currentPath = $ParentPath
    foreach ($segment in ($relativePath -split '[\\/]')) {
        $currentPath = Join-Path $currentPath $segment
        $item = Get-Item -LiteralPath $currentPath -Force
        if (($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
            return $true
        }
    }

    return $false
}

function Add-JsonKeys {
    param(
        [object]$Value,
        [string]$Prefix,
        [System.Collections.Generic.HashSet[string]]$Keys
    )

    if ($Value -isnot [System.Collections.IDictionary]) {
        return
    }

    foreach ($key in $Value.Keys) {
        $keyName = [string]$key
        $fullKey = if ($Prefix) { "$Prefix.$keyName" } else { $keyName }
        $child = $Value[$key]

        if ($child -is [System.Collections.IDictionary]) {
            Add-JsonKeys -Value $child -Prefix $fullKey -Keys $Keys
        }
        else {
            [void]$Keys.Add($fullKey)
        }
    }
}

$workspace = [System.IO.Path]::GetFullPath((Get-Location).Path)
$localesDirectory = if ([System.IO.Path]::IsPathRooted($LocalesPath)) {
    [System.IO.Path]::GetFullPath($LocalesPath)
}
else {
    [System.IO.Path]::GetFullPath((Join-Path $workspace $LocalesPath))
}

if (-not (Test-Path -LiteralPath $localesDirectory -PathType Container)) {
    Write-Output "::error::$localesDirectory`: locale directory does not exist"
    exit 1
}

if (-not (Test-PathWithinDirectory -CandidatePath $localesDirectory -ParentPath $workspace)) {
    Write-Output "::error::$localesDirectory`: locale directory must be inside the workspace"
    exit 1
}

if (Test-PathContainsReparsePoint -CandidatePath $localesDirectory -ParentPath $workspace) {
    Write-Output "::error::$localesDirectory`: locale directory must not traverse symlinks"
    exit 1
}

if (
    [System.IO.Path]::GetFileName($AuthoritativeSource) -cne $AuthoritativeSource -or
    $AuthoritativeSource.Contains('/') -or
    $AuthoritativeSource.Contains('\')
) {
    Write-Output '::error::authoritative_source must be a file name, not a path'
    exit 1
}

$authoritativePath = [System.IO.Path]::GetFullPath((Join-Path $localesDirectory $AuthoritativeSource))
if (-not (Test-PathWithinDirectory -CandidatePath $authoritativePath -ParentPath $localesDirectory)) {
    Write-Output '::error::authoritative source must resolve inside the locale directory'
    exit 1
}

if (-not (Test-Path -LiteralPath $authoritativePath -PathType Leaf)) {
    Write-Output "::error::$authoritativePath`: authoritative file does not exist"
    exit 1
}

if (Test-PathContainsReparsePoint -CandidatePath $authoritativePath -ParentPath $localesDirectory) {
    Write-Output "::error::$authoritativePath`: authoritative source must not be a symlink"
    exit 1
}

try {
    $authoritativeJson = Get-Content -LiteralPath $authoritativePath -Raw |
        ConvertFrom-Json -AsHashtable -Depth 100 -ErrorAction Stop
}
catch {
    Write-Output "::error::$authoritativePath`: $($_.Exception.Message)"
    exit 1
}

$authoritativeKeys = [System.Collections.Generic.HashSet[string]]::new()
Add-JsonKeys -Value $authoritativeJson -Prefix '' -Keys $authoritativeKeys

$hasErrors = $false
$localeFiles = Get-ChildItem -LiteralPath $localesDirectory -File -Filter '*.json' |
    Sort-Object -Property Name

foreach ($localeFile in $localeFiles) {
    $localePath = [System.IO.Path]::GetFullPath($localeFile.FullName)
    if ($localePath -eq $authoritativePath) {
        continue
    }

    if (-not (Test-PathWithinDirectory -CandidatePath $localePath -ParentPath $localesDirectory)) {
        Write-Output "::error::$localePath`: locale file resolves outside the locale directory"
        $hasErrors = $true
        continue
    }

    if (Test-PathContainsReparsePoint -CandidatePath $localePath -ParentPath $localesDirectory) {
        Write-Output "::error::$localePath`: locale file must not be a symlink"
        $hasErrors = $true
        continue
    }

    try {
        $localeJson = Get-Content -LiteralPath $localePath -Raw |
            ConvertFrom-Json -AsHashtable -Depth 100 -ErrorAction Stop
    }
    catch {
        Write-Output "::error::$localePath`: $($_.Exception.Message)"
        $hasErrors = $true
        continue
    }

    $localeKeys = [System.Collections.Generic.HashSet[string]]::new()
    Add-JsonKeys -Value $localeJson -Prefix '' -Keys $localeKeys

    $missingKeys = @($authoritativeKeys | Where-Object { -not $localeKeys.Contains($_) } | Sort-Object)
    $extraKeys = @($localeKeys | Where-Object { -not $authoritativeKeys.Contains($_) } | Sort-Object)

    if ($missingKeys.Count -gt 0 -or $extraKeys.Count -gt 0) {
        $hasErrors = $true

        if ($missingKeys.Count -gt 0) {
            Write-Output "::error::$localePath`: missing keys:"
            $missingKeys | ForEach-Object { Write-Output "  - $_" }
        }

        if ($extraKeys.Count -gt 0) {
            Write-Output "::error::$localePath`: extra keys:"
            $extraKeys | ForEach-Object { Write-Output "  - $_" }
        }
    }
}

if ($hasErrors) {
    exit 1
}

Write-Output "All locale key sets match $AuthoritativeSource."
