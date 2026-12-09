@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 10 SDK was not found.
  echo Install the .NET 10 SDK, then run this file again.
  pause
  exit /b 1
)
dotnet run --project "src\MinecraftServerHub\MinecraftServerHub.csproj"
if errorlevel 1 pause
