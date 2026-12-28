@echo off
setlocal
rem 1) NumPad.exe (keyboard, uiAccess - Windows starts it only when signed and installed in Program Files)
rem 2) NumPad-Setup.exe (installer and quiet updater) with the signed NumPad.exe inside
rem Usage: build.bat [nosign]
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "OPT=/nologo /target:winexe /optimize+ /codepage:65001 /win32icon:NumPad.ico /resource:NumPad.ico,NumPad.ico /resource:texts.txt,texts.txt /resource:MaxaSoft-logo.png,MaxaSoft.png /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /r:Microsoft.CSharp.dll"
if not exist build mkdir build
powershell -NoProfile -ExecutionPolicy Bypass -File pack.ps1
if errorlevel 1 exit /b 1
if exist build\NumPad.exe del /q build\NumPad.exe
if exist NumPad-Setup.exe del /q NumPad-Setup.exe
"%CSC%" %OPT% /win32manifest:NumPad.app.manifest /resource:build\words.pak,words.pak /out:build\NumPad.exe NumPad.cs Languages.cs Update.cs Windows.cs
if errorlevel 1 exit /b 1
if /i not "%~1"=="nosign" powershell -NoProfile -ExecutionPolicy Bypass -File sign.ps1 -Path "%~dp0build\NumPad.exe"
if errorlevel 1 exit /b 1
"%CSC%" %OPT% /win32manifest:NumPad.manifest /resource:build\NumPad.exe,NumPad.app.exe /out:NumPad-Setup.exe NumPad.cs Languages.cs Update.cs Windows.cs
if errorlevel 1 exit /b 1
if /i not "%~1"=="nosign" powershell -NoProfile -ExecutionPolicy Bypass -File sign.ps1 -Path "%~dp0NumPad-Setup.exe"
if errorlevel 1 exit /b 1
echo [OK] %~dp0NumPad-Setup.exe
