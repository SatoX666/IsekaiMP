param([string]$RepositoryRoot = (Join-Path $PSScriptRoot '..'))
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $RepositoryRoot).Path
$artifacts = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
$stage = Join-Path $artifacts ([Guid]::NewGuid().ToString('N'))
$mod = Join-Path $stage 'IsekaiMP'
New-Item -ItemType Directory -Path $mod -Force | Out-Null
try {
    foreach ($entry in @('About','Compat','LoadFolders.xml')) {
        Copy-Item -LiteralPath (Join-Path $root $entry) -Destination $mod -Recurse
    }
    $archive = Join-Path $artifacts 'IsekaiMP-Workshop-1.6.zip'
    Compress-Archive -LiteralPath $mod -DestinationPath $archive -Force
    Get-Item -LiteralPath $archive
} finally {
    $resolvedStage = (Resolve-Path -LiteralPath $stage).Path
    $resolvedArtifacts = (Resolve-Path -LiteralPath $artifacts).Path
    if ([IO.Path]::GetDirectoryName($resolvedStage) -eq $resolvedArtifacts) {
        Remove-Item -LiteralPath $resolvedStage -Recurse -Force
    } else {
        throw 'Unexpected staging path'
    }
}
