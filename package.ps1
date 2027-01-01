param([switch]$FetchEngine, [switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    # Always compile a fresh, per-user build. Never package a local installation.
    & .\build.ps1 -FetchEngine:$FetchEngine -Test:$Test
    $build = Join-Path $PSScriptRoot 'build\CloudPort-Dark'
    $version = [version](Get-Item "$build\CloudPort.exe").VersionInfo.FileVersion
    $out = Join-Path $PSScriptRoot ('releases\v' + $version.ToString(3))
    New-Item -ItemType Directory -Path $out -Force | Out-Null
    $name = 'CloudPort-Windows-x64.zip'
    $archive = Join-Path $out $name
    $inputs = @(
        "$build\CloudPort.exe"
        "$build\rclone-cn.exe"
        "$build\LICENSE"
        "$build\rclone-LICENSE.txt"
        "$PSScriptRoot\docs\Start.txt"
    )
    foreach ($file in $inputs) {
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing file: $file" }
    }
    Compress-Archive -LiteralPath $inputs -DestinationPath $archive -CompressionLevel Optimal -Force
    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name" | Set-Content -LiteralPath "$archive.sha256" -Encoding Ascii
    Get-Item -LiteralPath $archive, "$archive.sha256" | Select-Object FullName, Length
} finally {
    Pop-Location
}
