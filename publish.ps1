[CmdletBinding()]
param(
    [ValidateSet('win-x64', 'win-x86', 'win-arm64', 'all')]
    [string]$Runtime = 'all'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'LanNotifier\LanNotifier.csproj'
$runtimes = if ($Runtime -eq 'all') {
    @('win-x64', 'win-x86', 'win-arm64')
} else {
    @($Runtime)
}

foreach ($targetRuntime in $runtimes) {
    $output = Join-Path $PSScriptRoot "artifacts\$targetRuntime"
    Write-Host "Publishing LAN Notifier for $targetRuntime..."
    dotnet publish $project `
        --configuration Release `
        --runtime $targetRuntime `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=None `
        --output $output

    if ($LASTEXITCODE -ne 0) {
        throw "Publishing $targetRuntime failed with exit code $LASTEXITCODE."
    }
}

Write-Host "Done. Standalone executables are available in the artifacts directory."
