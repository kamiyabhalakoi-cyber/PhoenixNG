# Builds the real Windows EXE (run on Windows with .NET 8 SDK or Visual Studio).
# Usage:
#   pwsh -File scripts/build.ps1              # EXE only
#   pwsh -File scripts/build.ps1 -WithCores   # EXE + download cores into publish folder

param(
    [string]$Config = "Release",
    [switch]$WithCores
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

Write-Host "Publishing PhoenixNG ($Config, win-x64, self-contained, single-file) ..."
dotnet publish "$root/src/PhoenixNG/PhoenixNG.csproj" -c $Config -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -o "$root/publish/PhoenixNG"

Copy-Item "$root/LICENSE" "$root/publish/PhoenixNG/" -Force
Copy-Item "$root/README.md" "$root/publish/PhoenixNG/" -Force

if ($WithCores) {
    & "$root/scripts/download-cores.ps1" -Out "$root/publish/PhoenixNG/bin"
}

$zip = "$root/PhoenixNG-win-x64.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path "$root/publish/PhoenixNG/*" -DestinationPath $zip -Force

Write-Host ""
Write-Host "DONE:"
Write-Host (" EXE : " + (Join-Path $root "publish/PhoenixNG/PhoenixNG.exe"))
Write-Host (" ZIP : " + $zip)
