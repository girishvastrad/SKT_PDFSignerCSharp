@echo off
setlocal EnableDelayedExpansion

echo ============================================================
echo  GlowDigit Technologies PDF Signer - Build ^& Installer Generator
echo ============================================================
echo.

:: ── Configuration ──────────────────────────────────────────────
set "PROJECT_DIR=%~dp0"
set "PROJECT_FILE=%PROJECT_DIR%PDFSignerCSharp.csproj"
set "PUBLISH_DIR=%PROJECT_DIR%bin\Release\net8.0-windows\win-x64\publish"
set "DIST_DIR=%PROJECT_DIR%dist"
set "ISS_FILE=%PROJECT_DIR%installer.iss"
set "OUTPUT_DIR=%PROJECT_DIR%installer-output"

:: Common Inno Setup install locations
set "ISCC="
if exist "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" set "ISCC=C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if exist "C:\Program Files\Inno Setup 6\ISCC.exe"       set "ISCC=C:\Program Files\Inno Setup 6\ISCC.exe"
if exist "C:\Program Files (x86)\Inno Setup 5\ISCC.exe" set "ISCC=C:\Program Files (x86)\Inno Setup 5\ISCC.exe"
if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"

:: ── Step 1: Kill running instance ─────────────────────────────
echo [1/5] Stopping any running instances...
taskkill /F /IM "SukirthiTech Bulk Pdf Signer.exe" >nul 2>&1
timeout /t 2 /nobreak >nul
echo       Done.
echo.

:: ── Step 2: dotnet publish ─────────────────────────────────────
echo [2/5] Publishing application (Release, win-x64, self-contained)...
cd /d "%PROJECT_DIR%"
dotnet clean "%PROJECT_FILE%" -c Release -r win-x64
dotnet publish "%PROJECT_FILE%" ^
    -c Release ^
    -r win-x64 ^
    --self-contained true ^
    /p:PublishSingleFile=true ^
    /p:EnableCompressionInSingleFile=true ^
    /p:IncludeNativeLibrariesForSelfExtract=true ^
    --output "%PUBLISH_DIR%"

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] dotnet publish FAILED. Aborting.
    pause
    exit /b 1
)
echo       Publish successful.
echo.

:: ── Step 3: Stage dist folder ─────────────────────────────────
echo [3/5] Staging dist folder...

:: Clean old dist (but never delete install.dat / license.key)
if exist "%DIST_DIR%" (
    echo       Removing old dist contents...
    for /f "delims=" %%F in ('dir /b /a-d "%DIST_DIR%" 2^>nul') do (
        if /i not "%%F"=="install.dat" if /i not "%%F"=="license.key" (
            del /f /q "%DIST_DIR%\%%F" >nul 2>&1
        )
    )
    :: Remove sub-directories
    for /d %%D in ("%DIST_DIR%\*") do rd /s /q "%%D" >nul 2>&1
) else (
    mkdir "%DIST_DIR%"
)

:: Copy published output to dist
xcopy /E /I /Y /Q "%PUBLISH_DIR%\*" "%DIST_DIR%\" >nul
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Failed to copy files to dist. Aborting.
    pause
    exit /b 1
)

:: Copy app icon to dist (installer.iss embeds it from project root, but good to have)
if exist "%PROJECT_DIR%app.ico" copy /Y "%PROJECT_DIR%app.ico" "%DIST_DIR%\app.ico" >nul

echo       Dist staging complete.
echo.

:: ── Step 4: Verify Inno Setup ─────────────────────────────────
echo [4/5] Locating Inno Setup compiler...
if "!ISCC!"=="" (
    echo.
    echo [WARNING] Inno Setup 6 not found in default locations.
    echo           Please install it from: https://jrsoftware.org/isdl.php
    echo           Or set the ISCC variable manually in this script.
    echo.
    echo           Skipping installer generation. The published EXE is at:
    echo           %PUBLISH_DIR%\SukirthiTech Bulk Pdf Signer.exe
    echo.
    pause
    exit /b 0
)
echo       Found: !ISCC!
echo.

:: ── Step 5: Run Inno Setup ────────────────────────────────────
echo [5/5] Compiling installer...
if not exist "%OUTPUT_DIR%" mkdir "%OUTPUT_DIR%"

"!ISCC!" "%ISS_FILE%"

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] Inno Setup compilation FAILED.
    pause
    exit /b 1
)

echo.
echo ============================================================
echo  SUCCESS! Installer generated in:
echo  %OUTPUT_DIR%
echo ============================================================
echo.

:: Open output folder in Explorer
explorer "%OUTPUT_DIR%"

pause
endlocal
