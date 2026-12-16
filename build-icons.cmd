@echo off
setlocal
cd /d "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "gen=%TEMP%\RozoraIconBuilder-%RANDOM%-%RANDOM%.exe"
"%fx%\csc.exe" /nologo /out:"%gen%" /r:"%fx%\WPF\PresentationCore.dll" /r:"%fx%\WPF\PresentationFramework.dll" /r:"%fx%\WPF\WindowsBase.dll" /r:System.Xaml.dll /resource:brand\rozora.svg,rozora.svg /resource:brand\tray.svg,tray.svg /resource:brand\wordmark.svg,wordmark.svg Brand.cs brand\IconBuilder.cs
if errorlevel 1 exit /b 1
"%gen%"
set "code=%errorlevel%"
del "%gen%"
exit /b %code%
