@echo off
setlocal
rem Builds the single-file NumPad-Setup.exe and signs it with your own certificate
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "OUT=%~dp0NumPad-Setup.exe"
if exist "%OUT%" del /q "%OUT%"
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:"%~dp0NumPad.ico" /win32manifest:"%~dp0NumPad.manifest" /resource:"%~dp0NumPad.ico",NumPad.ico /resource:"%~dp0words_bg.gz",words_bg.gz /resource:"%~dp0words_en.gz",words_en.gz /out:"%OUT%" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll "%~dp0NumPad.cs"
if not exist "%OUT%" (
  echo.
  echo [X] Compile error - NumPad-Setup.exe was not created.
  pause
  exit /b 1
)
echo [OK] NumPad-Setup.exe compiled.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0sign.ps1" -Path "%OUT%"
echo.
echo Ready: %OUT%
pause
