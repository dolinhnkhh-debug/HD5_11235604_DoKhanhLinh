@echo off
chcp 65001 >nul
title He thong quan ly lich hen Remedy
cd /d "%~dp0Remedy.Api"
set "DN="

rem 1. Tim .NET 8 SDK: tren PATH, roi cac thu muc cai dat thuong gap
for /f "delims=" %%P in ('where dotnet 2^>nul') do (
  if not defined DN (
    "%%P" --list-sdks 2>nul | findstr /b "8." >nul && set "DN=%%~dpP"
  )
)
for %%D in ("%LOCALAPPDATA%\Microsoft\dotnet" "%USERPROFILE%\.dotnet" "%ProgramFiles%\dotnet") do (
  if not defined DN if exist "%%~D\dotnet.exe" (
    "%%~D\dotnet.exe" --list-sdks 2>nul | findstr /b "8." >nul && set "DN=%%~D"
  )
)

if not defined DN (
  echo.
  echo CHUA TIM THAY .NET 8 SDK TREN MAY.
  echo Cach lam tay: vao https://dotnet.microsoft.com/download/dotnet/8.0
  echo   cot SDK, dong Windows, muc Binaries, bam x64 de tai file .zip,
  echo   roi giai nen vao thu muc: %LOCALAPPDATA%\Microsoft\dotnet
  echo   sau do chay lai file ChayDemo.bat nay.
  pause
  exit /b 1
)

set "DOTNET_ROOT=%DN%"
set "PATH=%DN%;%PATH%"
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_NOLOGO=1"

echo Dang khoi dong he thong Remedy tai http://localhost:5080 ...
echo (Dong cua so nay de tat he thong)
start "" cmd /c "timeout /t 15 >nul & start http://localhost:5080"
"%DN%\dotnet.exe" run --launch-profile Remedy.Api
pause
