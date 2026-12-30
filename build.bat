@echo off
rem Builds TslGameTrim with the C# compiler that is part of Windows. Nothing to download.
rem   build.bat         build\TslGameTrim.exe
rem   build.bat test    run the unit tests
rem   build.bat dev     test build without admin rights, plus a stand-in for the game
setlocal enabledelayedexpansion
cd /d "%~dp0"
set "NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%NET%\csc.exe" set "NET=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%NET%\csc.exe" echo .NET Framework 4 compiler not found.& exit /b 1
set "CSC=%NET%\csc.exe"
if not exist build mkdir build

set "LANGS="
for %%f in (src\lang\*.txt) do set "LANGS=!LANGS! /resource:%%f,lang.%%~nxf"
set "FLAGS="
for %%f in (assets\flags\*.png) do set "FLAGS=!FLAGS! /resource:%%f,flag.%%~nxf"
set "CATS="
for %%f in (assets\cats\*.png) do set "CATS=!CATS! /resource:%%f,cat.%%~nxf"
set "WPF=/lib:%NET%\WPF /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:WindowsFormsIntegration.dll /r:System.Xaml.dll"
set "APP=/nologo /codepage:65001 /optimize+ /target:winexe /platform:anycpu %WPF% /win32icon:assets\icon.ico /resource:assets\icon.ico,icon.ico /resource:assets\logo.png,logo.png /resource:assets\scene.jpg,scene.jpg /resource:src\ui\MainWindow.xaml,MainWindow.xaml%LANGS%%FLAGS%%CATS%"

if /i "%~1"=="test" (
    "%CSC%" /nologo /codepage:65001 /out:build\tests.exe%LANGS% tests\EngineTests.cs src\Engine.cs src\BackgroundRun.cs src\Settings.cs src\Strings.cs src\AppInfo.cs src\Updater.cs src\GameLauncher.cs src\Installer.cs || exit /b 1
    build\tests.exe
    exit /b
)
if /i "%~1"=="dev" (
    "%CSC%" /nologo /target:winexe /out:build\FakeTslGame.exe tests\FakeTslGame.cs || exit /b 1
    "%CSC%" %APP% /define:DEV /win32manifest:assets\dev.manifest /out:build\TslGameTrim-dev.exe src\*.cs src\ui\*.cs
    exit /b
)
"%CSC%" %APP% /win32manifest:assets\app.manifest /out:build\TslGameTrim.exe src\*.cs src\ui\*.cs || exit /b 1
echo Done: %CD%\build\TslGameTrim.exe
