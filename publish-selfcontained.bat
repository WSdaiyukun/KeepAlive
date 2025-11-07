@echo off
REM publish-selfcontained.bat
REM Place this .bat in the project root (same folder as KeepAlive.csproj and Program.cs).
REM Double-click or run from cmd to publish a 64-bit self-contained single-file exe (no trimming).

set RUNTIME=win-x64
set CONFIG=Release
set OUTDIR=publish

echo Checking for dotnet...
dotnet --version >nul 2>&1
if errorlevel 1 (
  echo ERROR: .NET SDK not found in PATH. Please install .NET 6+ SDK: https://dotnet.microsoft.com/download
  pause
  exit /b 1
)

echo Restoring packages...
dotnet restore
if errorlevel 1 (
  echo Restore failed.
  pause
  exit /b 1
)

echo Publishing self-contained single-file (no trimming) for %RUNTIME%...
dotnet publish -c %CONFIG% -r %RUNTIME% --self-contained true /p:PublishSingleFile=true /p:PublishTrimmed=false /p:IncludeNativeLibrariesForSelfExtract=true -o %OUTDIR%
if errorlevel 1 (
  echo Publish failed.
  pause
  exit /b 1
)

echo Publish succeeded.
echo Output directory: %CD%\%OUTDIR%
echo To run: cd %OUTDIR% && KeepAlive.exe [deviceNameSubstring] [amplitude]
echo Example: KeepAlive.exe "AirPods" 0.0005
pause