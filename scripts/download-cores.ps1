# Downloads the latest official core binaries (Windows) from GitHub releases.
# Usage:
#   pwsh -File scripts/download-cores.ps1                 # all cores into .\bin
#   pwsh -File scripts/download-cores.ps1 -Out publish\PhoenixNG\bin -Core xray

param(
    [string]$Out = "bin",
    [ValidateSet("all", "xray", "sing-box", "mihomo")]
    [string]$Core = "all"
)

$ErrorActionPreference = "Stop"

function Get-WindowsAssetUrl($repo, $match) {
    $api = Invoke-RestMethod "https://api.github.com/repos/$repo/releases/latest" -Headers @{ "User-Agent" = "PhoenixNG" }
    $asset = $api.assets | Where-Object { $_.name -like "*$match*" -and $_.name -like "*.zip" } | Select-Object -First 1
    if (-not $asset) { throw "Windows asset not found: $repo ($match)" }
    return $asset.browser_download_url
}

New-Item -ItemType Directory -Force -Path $Out | Out-Null
$cores = if ($Core -eq "all") { @("xray", "sing-box", "mihomo") } else { @($Core) }

foreach ($c in $cores) {
    $repo = switch ($c) {
        "xray"     { "XTLS/Xray-core" }
        "sing-box" { "SagerNet/sing-box" }
        default    { "MetaCubeX/mihomo" }
    }
    $match = if ($c -eq "xray") { "windows-64" } else { "windows-amd64" }
    $url = Get-WindowsAssetUrl $repo $match
    Write-Host "Downloading $c : $url"
    $zip = Join-Path $Out "core-tmp.zip"
    Invoke-WebRequest $url -OutFile $zip -Headers @{ "User-Agent" = "PhoenixNG" }
    Expand-Archive $zip $Out -Force
    Remove-Item $zip -Force
}

Write-Host ""
Write-Host "Cores ready in $Out :"
Get-ChildItem $Out -Recurse -Include *.exe | ForEach-Object { Write-Host (" - " + $_.FullName) }
