@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 10 SDK was not found. Install it before publishing.
  pause
  exit /b 1
)
dotnet publish "src\MinecraftServerHub\MinecraftServerHub.csproj" -c Release -r win-x64 --self-contained true -o "dist\win-x64" /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
if errorlevel 1 (
  echo Publish failed. Read the build errors above.
  pause
  exit /b 1
)
echo.
echo Published app: dist\win-x64\MinecraftServerHub.exe
pause
