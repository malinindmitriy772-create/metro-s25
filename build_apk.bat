@echo off
rem ===========================================================================
rem  MetroS25 - one-command Android APK build (Windows)
rem
rem    build_apk.bat                          (double-click or run from cmd)
rem    build_apk.bat dev                      development APK (debuggable)
rem    build_apk.bat --unity "C:\Program Files\Unity\Hub\Editor\6000.0.32f1\Editor\Unity.exe"
rem    build_apk.bat --bootstrap              URP assets + scene + NavMesh only
rem
rem  Runs Unity 6 in batchmode; the editor script creates the URP assets, bakes the
rem  NavMesh, applies the Galaxy S25 Player Settings and builds build\MetroS25.apk.
rem  Full Unity log: build\build_android_release.log
rem ===========================================================================
setlocal EnableExtensions
cd /d "%~dp0"
set "PROJECT_DIR=%CD%"
set "MODE=release"
set "TASK=build"
set "UNITY=%UNITY_PATH%"
set "PF86=%ProgramFiles(x86)%"
rem pause only when the file was double-clicked (no console stays open otherwise)
set "DO_PAUSE="
echo %cmdcmdline% | find /i "%~nx0" >nul && set "DO_PAUSE=1"

:parse
if "%~1"=="" goto after_parse
if /i "%~1"=="dev"          ( set "MODE=dev"      & shift & goto parse )
if /i "%~1"=="development"  ( set "MODE=dev"      & shift & goto parse )
if /i "%~1"=="release"      ( set "MODE=release"  & shift & goto parse )
if /i "%~1"=="--bootstrap"  ( set "TASK=bootstrap" & shift & goto parse )
if /i "%~1"=="--unity"      ( set "UNITY=%~2"     & shift & shift & goto parse )
if /i "%~1"=="-u"           ( set "UNITY=%~2"     & shift & shift & goto parse )
if /i "%~1"=="--help"       goto usage
if /i "%~1"=="-h"           goto usage
echo Unknown argument: %~1
goto usage

:after_parse
if defined UNITY if exist "%UNITY%" goto have_unity
if defined UNITY (
  echo [warn] UNITY_PATH / --unity not found: "%UNITY%"
  set "UNITY="
)

:detect
for /f "delims=" %%D in ('dir /b /ad /o-n "%ProgramFiles%\Unity\Hub\Editor" 2^>nul') do (
  if exist "%ProgramFiles%\Unity\Hub\Editor\%%D\Editor\Unity.exe" (
    set "UNITY=%ProgramFiles%\Unity\Hub\Editor\%%D\Editor\Unity.exe"
    goto have_unity
  )
)
for /f "delims=" %%D in ('dir /b /ad /o-n "%PF86%\Unity\Hub\Editor" 2^>nul') do (
  if exist "%PF86%\Unity\Hub\Editor\%%D\Editor\Unity.exe" (
    set "UNITY=%PF86%\Unity\Hub\Editor\%%D\Editor\Unity.exe"
    goto have_unity
  )
)
for /f "delims=" %%D in ('dir /b /ad /o-n "%ProgramFiles%\Unity\Editor" 2^>nul') do (
  if exist "%ProgramFiles%\Unity\Editor\%%D\Editor\Unity.exe" (
    set "UNITY=%ProgramFiles%\Unity\Editor\%%D\Editor\Unity.exe"
    goto have_unity
  )
)
goto no_unity

:have_unity
if /i "%TASK%"=="bootstrap" (
  set "METHOD=BuildScript.Bootstrap"
  set "LOG=build/build_bootstrap.log"
) else (
  if /i "%MODE%"=="dev" (
    set "METHOD=BuildScript.BuildAndroidApkDevelopment"
    set "LOG=build/build_android_dev.log"
  ) else (
    set "METHOD=BuildScript.BuildAndroidApk"
    set "LOG=build/build_android_release.log"
  )
)
set "REPORT=build\build_report_release.txt"
if /i "%MODE%"=="dev" set "REPORT=build\build_report_dev.txt"
set "APK=build\MetroS25.apk"
if /i "%MODE%"=="dev" set "APK=build\MetroS25_dev.apk"

if not exist build mkdir build
set "GRAPHICS=-nographics"
if "%S25_NOGRAPHICS%"=="0" set "GRAPHICS="

echo ==============================================================
echo  MetroS25 build
echo    project : %PROJECT_DIR%
echo    unity   : %UNITY%
echo    task    : %TASK% (%MODE%)
echo    method  : %METHOD%
echo    log     : %LOG%
echo  First run imports the project (5-15 min) and bakes the NavMesh.
echo ==============================================================

"%UNITY%" -batchmode %GRAPHICS% -quit -projectPath "%PROJECT_DIR%" -buildTarget Android -accept-apiupdate -executeMethod %METHOD% -logFile "%LOG%"
set "STATUS=%ERRORLEVEL%"

echo.
if exist "%REPORT%" (
  echo --------------- %REPORT% ---------------
  type "%REPORT%"
)

if /i "%TASK%"=="bootstrap" (
  if not "%STATUS%"=="0" goto bootstrap_failed
  echo Bootstrap OK - URP assets, scene components and NavMesh are ready.
  goto done_ok
)

if exist "%APK%" (
  echo --------------- APK ready ---------------
  dir /b /-c "%APK%"
  echo Install:  adb install -r "%APK%"
  echo Logcat :  adb logcat -s Unity
  goto done_ok
)

echo BUILD FAILED - no %APK% produced.
echo Last 40 log lines (%LOG%):
powershell -NoProfile -Command "Get-Content -Tail 40 '%LOG%'" 2>nul
echo.
echo Most common causes: Android Build Support not installed, Unity licence not activated,
echo or the project is still importing (run: build_apk.bat --bootstrap once first).
goto done_fail

:bootstrap_failed
echo Bootstrap FAILED - see %LOG%
goto done_fail

:no_unity
echo Unity 6 editor not found.
echo   Pass it explicitly:  build_apk.bat --unity "C:\Program Files\Unity\Hub\Editor\6000.0.32f1\Editor\Unity.exe"
echo   or set UNITY_PATH before running.
echo   Install Unity 6000.0.32f1 + Android Build Support (SDK/NDK/OpenJDK) from Unity Hub first.
if defined DO_PAUSE pause
exit /b 2

:usage
echo.
echo Usage: build_apk.bat [dev^|release] [--unity "path\to\Unity.exe"] [--bootstrap]
if defined DO_PAUSE pause
exit /b 2

:done_ok
if defined PROMPT if "%~1"=="" pause
exit /b 0

:done_fail
if defined PROMPT if "%~1"=="" pause
exit /b 1
