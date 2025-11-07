<#
publish-selfcontained.ps1
Place this script in the project root. Run in PowerShell.
#>

param(
  [string] $Runtime = "win-x64",
  [string] $Configuration = "Release",
  [string] $OutDir = "publish"
)

Write-Host "Checking for dotnet..."
$dot = & dotnet --version 2>$null
if ($LASTEXITCODE -ne 0) {
  Write-Error ".NET SDK not found. Install .NET 6+ SDK: https://dotnet.microsoft.com/download"
  exit 1
}
Write-Host ".NET SDK version:" $dot

Write-Host "Restoring packages..."
& dotnet restore
if ($LASTEXITCODE -ne 0) {
  Write-Error "dotnet restore failed."
  exit 1
}

Write-Host "Publishing self-contained single-file (no trimming) for $Runtime..."
& dotnet publish -c $Configuration -r $Runtime --self-contained true /p:PublishSingleFile=true /p:PublishTrimmed=false /p:IncludeNativeLibrariesForSelfExtract=true -o $OutDir
if ($LASTEXITCODE -ne 0) {
  Write-Error "dotnet publish failed."
  exit 1
}

$full = Join-Path (Get-Location) $OutDir
Write-Host "Publish succeeded."
Write-Host "Output directory: $full"
Write-Host "To run: cd $OutDir; .\KeepAlive.exe [deviceNameSubstring] [amplitude]"
Write-Host 'Example: .\KeepAlive.exe "AirPods" 0.0005'
Pause