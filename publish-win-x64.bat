@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 10 SDK was not found.
  pause
  exit /b 1
)
dotnet publish "src\MinecraftServerHub\MinecraftServerHub.csproj" -c Release -r win-x64 --self-contained true -o "publish" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false
if errorlevel 1 pause
