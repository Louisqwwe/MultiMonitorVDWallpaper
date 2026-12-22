@echo off
setlocal
pushd "%~dp0"

set "FWDIR=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FWDIR%\csc.exe" (
    set "FWDIR=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
)

set "CSC=%FWDIR%\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x csc.exe not found.
    pause
    popd
    exit /b 1
)

if not exist "MultiMonitorVDWallpaper.cs" (
    echo [ERROR] MultiMonitorVDWallpaper.cs not found in current folder.
    pause
    popd
    exit /b 1
)

if not exist "app.manifest" (
    echo [ERROR] app.manifest not found in current folder.
    pause
    popd
    exit /b 1
)

set "WPFDIR=%FWDIR%\WPF"
if not exist "%WPFDIR%\PresentationCore.dll" (
    echo [ERROR] PresentationCore.dll not found under %WPFDIR%.
    pause
    popd
    exit /b 1
)

if not exist "%WPFDIR%\WindowsBase.dll" (
    echo [ERROR] WindowsBase.dll not found under %WPFDIR%.
    pause
    popd
    exit /b 1
)

echo [INFO] Compiler: %CSC%
echo [INFO] Compiling MultiMonitorVDWallpaper.exe ...

"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32manifest:app.manifest /r:"%FWDIR%\System.dll" /r:"%FWDIR%\System.Core.dll" /r:"%FWDIR%\System.Drawing.dll" /r:"%FWDIR%\System.Windows.Forms.dll" /r:"%FWDIR%\System.Xaml.dll" /r:"%WPFDIR%\WindowsBase.dll" /r:"%WPFDIR%\PresentationCore.dll" /out:"MultiMonitorVDWallpaper.exe" "MultiMonitorVDWallpaper.cs"

if errorlevel 1 (
    echo [ERROR] Build failed. Check the compiler output above.
    echo [HINT] If CS0016 occurred, exit the running MultiMonitorVDWallpaper.exe first.
    pause
    popd
    exit /b 1
)

echo [OK] Build succeeded: %CD%\MultiMonitorVDWallpaper.exe
popd
endlocal