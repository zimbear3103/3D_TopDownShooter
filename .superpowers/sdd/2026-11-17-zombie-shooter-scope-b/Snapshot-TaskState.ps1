param([Parameter(Mandatory = $true)][int]$TaskNumber)

$ErrorActionPreference = 'Stop'
$projectRoot = 'F:\3D_TopDownShooter'
$workspace = Join-Path $projectRoot '.superpowers/sdd/2026-11-17-zombie-shooter-scope-b'
$snapshot = Join-Path $workspace ('task-{0:00}-before' -f $TaskNumber)
$manifestPath = Join-Path $workspace ('task-{0:00}-before-manifest.json' -f $TaskNumber)
if (Test-Path -LiteralPath $manifestPath) { throw 'Existing task snapshot requires resume reconciliation.' }
$resolvedSnapshot = [IO.Path]::GetFullPath($snapshot)
if (-not $resolvedSnapshot.StartsWith(([IO.Path]::GetFullPath($workspace) + '\'), [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Snapshot path escaped workspace.'
}
New-Item -ItemType Directory -Path $snapshot -Force | Out-Null
$excludedLargeBinary = @('.fbx', '.png', '.tga', '.wav', '.mp3', '.ttf', '.otf', '.jpg', '.jpeg', '.exr', '.hdr')
$entries = @(foreach ($folder in @('Assets', 'Packages', 'ProjectSettings')) {
    Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -Recurse -File | ForEach-Object {
        $relativePath = $_.FullName.Substring($projectRoot.Length + 1).Replace('\', '/')
        if ($excludedLargeBinary -notcontains $_.Extension.ToLowerInvariant()) {
            $destination = Join-Path $snapshot $relativePath
            New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
            Copy-Item -LiteralPath $_.FullName -Destination $destination
        }
        [PSCustomObject]@{
            path = $relativePath
            hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash
            length = $_.Length
        }
    }
})
$entries | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 -LiteralPath $manifestPath
Write-Output ('Snapshot: ' + $snapshot)
Write-Output ('Manifest: ' + $manifestPath)
Write-Output ('Files hashed: ' + $entries.Count)
