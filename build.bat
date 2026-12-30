@echo off
rem Builds TslGameTrim with the C# compiler that is part of Windows. Nothing to download.
rem   build.bat         build\TslGameTrim.exe
rem   build.bat test    run the unit tests
rem   build.bat dev     test build without admin rights, plus a stand-in for the game
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" echo .NET Framework 4 compiler not found.& exit /b 1
if not exist build mkdir build
set "APP=/nologo /codepage:65001 /optimize+ /target:winexe /platform:anycpu /win32icon:assets\icon.ico /resource:assets\icon.ico,icon.ico"

if /i "%~1"=="test" (
    "%CSC%" /nologo /codepage:65001 /out:build\tests.exe tests\EngineTests.cs src\Engine.cs src\Settings.cs || exit /b 1
    build\tests.exe
    exit /b
)
if /i "%~1"=="dev" (
    "%CSC%" /nologo /target:winexe /out:build\FakeTslGame.exe tests\FakeTslGame.cs || exit /b 1
    "%CSC%" %APP% /define:DEV /win32manifest:assets\dev.manifest /out:build\TslGameTrim-dev.exe src\*.cs
    exit /b
)
"%CSC%" %APP% /win32manifest:assets\app.manifest /out:build\TslGameTrim.exe src\*.cs || exit /b 1
echo Done: %CD%\build\TslGameTrim.exe
