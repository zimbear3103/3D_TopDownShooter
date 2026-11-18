param(
    [Parameter(Mandatory = $true)][int]$TaskNumber,
    [Parameter(Mandatory = $true)][string]$BaseDirectory,
    [Parameter(Mandatory = $true)][string]$BaseManifest,
    [int]$Round = 0
)

$ErrorActionPreference = 'Stop'
$projectRoot = 'F:\3D_TopDownShooter'
$workspace = Join-Path $projectRoot '.superpowers/sdd/2026-11-17-zombie-shooter-scope-b'
$baseEntries = Get-Content -Raw -Encoding UTF8 -LiteralPath $BaseManifest | ConvertFrom-Json
if ($baseEntries.Count -lt 1 -or $baseEntries[0].path -isnot [string]) {
    throw 'Base manifest must contain a flat array of source entries.'
}
$currentEntries = @(foreach ($folder in @('Assets', 'Packages', 'ProjectSettings')) {
    Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -Recurse -File | ForEach-Object {
        [PSCustomObject]@{
            path = $_.FullName.Substring($projectRoot.Length + 1).Replace('\', '/')
            hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash
            length = $_.Length
        }
    }
})
$currentManifest = Join-Path $workspace ('task-{0:00}-after-r{1}-manifest.json' -f $TaskNumber, $Round)
$currentEntries | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 -LiteralPath $currentManifest
$beforeByPath = @{}
$afterByPath = @{}
foreach ($entry in $baseEntries) { $beforeByPath[$entry.path] = $entry }
foreach ($entry in $currentEntries) { $afterByPath[$entry.path] = $entry }
$changed = @($currentEntries | Where-Object {
    -not $beforeByPath.ContainsKey($_.path) -or $beforeByPath[$_.path].hash -ne $_.hash
} | Sort-Object path)
$removed = @($baseEntries | Where-Object { -not $afterByPath.ContainsKey($_.path) } | Sort-Object path)
$packagePath = Join-Path $workspace ('task-{0:00}-review-package-r{1}.md' -f $TaskNumber, $Round)
$emptyFile = Join-Path $workspace 'empty-review-file'
if (-not (Test-Path -LiteralPath $emptyFile)) { [IO.File]::WriteAllText($emptyFile, '') }
$builder = New-Object Text.StringBuilder
[void]$builder.AppendLine('# Task review package')
[void]$builder.AppendLine('Git metadata is absent. This package compares complete source manifests and file preimages.')
[void]$builder.AppendLine('Base manifest SHA256: ' + (Get-FileHash -Algorithm SHA256 -LiteralPath $BaseManifest).Hash)
[void]$builder.AppendLine('Current manifest SHA256: ' + (Get-FileHash -Algorithm SHA256 -LiteralPath $currentManifest).Hash)
[void]$builder.AppendLine(('Changed/added: {0}; removed: {1}' -f $changed.Count, $removed.Count))
[void]$builder.AppendLine('## Changed-file list')
foreach ($entry in $changed) {
    $status = if ($beforeByPath.ContainsKey($entry.path)) { 'MODIFIED' } else { 'ADDED' }
    [void]$builder.AppendLine(('- {0}: {1} ({2} bytes)' -f $status, $entry.path, $entry.length))
}
foreach ($entry in $removed) { [void]$builder.AppendLine('- REMOVED: ' + $entry.path) }
[void]$builder.AppendLine('## Diffs')
foreach ($entry in @($changed) + @($removed)) {
    $beforePath = if ($beforeByPath.ContainsKey($entry.path)) { Join-Path $BaseDirectory $entry.path } else { $emptyFile }
    $afterPath = if ($afterByPath.ContainsKey($entry.path)) { Join-Path $projectRoot $entry.path } else { $emptyFile }
    [void]$builder.AppendLine('### ' + $entry.path)
    if (-not $beforeByPath.ContainsKey($entry.path)) {
        $cloneSources = @{
            'Assets/ZombieWar/Scenes/Tests/ScopeBTest.unity' = 'Assets/ZombieWar/Scenes/GameplayZombie.unity'
            'Assets/ZombieWar/ScriptableObjects/Tests/ScopeBLevel.asset' = 'Assets/ZombieWar/ScriptableObjects/LevelData.asset'
            'Assets/ZombieWar/ScriptableObjects/Tests/CharacterScopeBTest.asset' = 'Assets/ZombieWar/ScriptableObjects/Character.asset'
            'Assets/ZombieWar/Prefabs/Map/LevelMap/ScopeBTest/ScopeBMap.prefab' = 'Assets/ZombieWar/Prefabs/Map/LevelMap/MapLevel1/MapLevel1.prefab'
        }
        if ($cloneSources.ContainsKey($entry.path)) {
            $clonePath = Join-Path $BaseDirectory $cloneSources[$entry.path]
            if (Test-Path -LiteralPath $clonePath) {
                $beforePath = $clonePath
                [void]$builder.AppendLine('ADDED CLONE: complete delta against baseline source ' + $cloneSources[$entry.path])
                [void]$builder.AppendLine('Clone-source SHA256: ' + (Get-FileHash -Algorithm SHA256 -LiteralPath $clonePath).Hash)
            }
        }
    }
    if (-not (Test-Path -LiteralPath $beforePath)) {
        $initialPath = Join-Path (Join-Path $workspace 'baseline') $entry.path
        if ($beforeByPath.ContainsKey($entry.path) -and (Test-Path -LiteralPath $initialPath) -and
            (Get-FileHash -Algorithm SHA256 -LiteralPath $initialPath).Hash -eq $beforeByPath[$entry.path].hash) {
            $beforePath = $initialPath
            [void]$builder.AppendLine('Preimage reused from identical initial snapshot binary.')
        }
        else {
            [void]$builder.AppendLine('UNAVAILABLE PREIMAGE: ' + $beforePath)
            continue
        }
    }
    $diffLines = @(& git -c core.quotePath=false -c core.autocrlf=false -c core.safecrlf=false diff --no-index --no-color -U10 -- $beforePath $afterPath 2>&1)
    $diffExit = $LASTEXITCODE
    if ($diffExit -gt 1) { throw ('git diff --no-index failed for ' + $entry.path + ': ' + ($diffLines -join [Environment]::NewLine)) }
    [void]$builder.AppendLine('```diff')
    foreach ($line in $diffLines) { [void]$builder.AppendLine([string]$line) }
    [void]$builder.AppendLine('```')
}
[IO.File]::WriteAllText($packagePath, $builder.ToString(), (New-Object Text.UTF8Encoding($false)))
Write-Output $packagePath
