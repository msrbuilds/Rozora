@echo off
setlocal
set "extra="
set target=rozora.exe
if /i "%~1"=="test" set target=Updated.exe
cd /d "%~dp0"
if /i "%~1"=="personal" (
    if not exist dist\personal mkdir dist\personal
    set target=dist\personal\rozora.exe
)
if /i "%~1"=="release" set target=dist\rozora.exe
if /i "%~1"=="gallery" (
    if not exist dist\widget-gallery mkdir dist\widget-gallery
    set target=dist\widget-gallery\rozora.exe
)
if /i "%~1"=="verify" set target=dist\Verify.exe
if /i "%~1"=="verify" set extra=/define:VERIFY /main:Verify tests\Verify.cs
if /i "%~1"=="store" (
    set target=dist\store\package\rozora.exe
    set extra=/define:STORE /platform:x64
)
if /i "%~1"=="storeverify" (
    set target=dist\store\Verify.exe
    set extra=/define:VERIFY,STORE /platform:x64 /main:Verify tests\Verify.cs store\StoreArtwork.cs
)
if /i "%~1"=="workspace" (
    if not exist dist\workspace mkdir dist\workspace
    set target=dist\workspace\rozora.exe
)
if /i "%~1"=="islamic" (
    if not exist dist\islamic mkdir dist\islamic
    set target=dist\islamic\rozora.exe
)
set "metadata=%ProgramFiles(x86)%\Windows Kits\10\UnionMetadata"
set "winmd="
for /d %%D in ("%metadata%\10.*") do if exist "%%D\Windows.winmd" set "winmd=%%D\Windows.winmd"
if not defined winmd (
  echo Install a Windows 10 or 11 SDK with Windows.winmd to build Rozora.
  exit /b 1
)
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist dist mkdir dist
for %%F in ("%target%") do set "fontpack=%%~nF.g.resources"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File brand\fonts\Pack.ps1 "dist\%fontpack%"
if errorlevel 1 exit /b 1
"%fx%\csc.exe" /nologo /resource:dist\%fontpack%,%fontpack% /codepage:65001 /target:winexe /optimize+ /win32icon:brand\Rozora.ico /resource:brand\Rozora.ico,Rozora.ico /resource:brand\rozora.svg,rozora.svg /resource:brand\tray.svg,tray.svg /resource:brand\wordmark.svg,wordmark.svg /out:%target% /r:"%fx%\WPF\PresentationCore.dll" /r:"%fx%\WPF\PresentationFramework.dll" /r:"%fx%\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Web.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:"%fx%\System.Runtime.WindowsRuntime.dll" /r:"%fx%\System.Runtime.dll" /r:"%winmd%" /r:System.IO.Compression.dll /r:System.Xml.Linq.dll /r:Microsoft.VisualBasic.dll /r:System.Management.dll /r:System.Security.dll Islamic.cs FaithArt.cs Readings.cs Workspaces.cs StylePreviews.cs Arrangement.cs Personalization.cs ClockFaces.cs Studio.cs WallpaperGlass.cs CardThemes.cs Developer.cs DeveloperSources.cs WidgetStyle.cs Productivity.cs Connections.cs Providers.cs Everyday.cs AudioControls.cs Utilities.cs LocalForecast.cs DesktopFreedom.cs Profiles.cs Widgets.cs Organize.cs Monitors.cs Feeds.cs Leisure.cs Playback.cs DashboardEditor.cs ResponsiveCards.cs CompactCards.cs WideCards.cs DashboardLayout.cs SettingsPanel.cs CardMenu.cs Setup.cs Updates.cs Brand.cs Clock.cs Dashboard.cs Sources.cs TokenHistory.cs TokenStrip.cs DesktopUsage.cs Appearance.cs Location.cs %extra%
if errorlevel 1 exit /b 1
if /i "%~1"=="islamic" (
    for %%F in (rozora.exe.config outlook.ps1 claude-usage.cjs README.md) do copy /Y %%F dist\islamic\ >nul
)
