@echo off
echo ========================================
echo Closing PDF Signer and Rebuilding
echo ========================================
echo.

echo Step 1: Closing any running instances...
taskkill /F /IM GlowDigitTechnologiesPDFSigner.exe 2>nul
timeout /t 2 /nobreak >nul

echo.
echo Step 2: Building Release version...
cd /d "%~dp0"
dotnet build --configuration Release --no-incremental

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo BUILD FAILED!
    pause
    exit /b 1
)

echo.
echo Step 3: Publishing...
dotnet publish -c Release -r win-x64 --self-contained true

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo PUBLISH FAILED!
    pause
    exit /b 1
)

echo.
echo ========================================
echo Build Complete! Starting application...
echo ========================================
echo.

cd bin\Release\net8.0-windows10.0.19041.0\win-x64\publish
start "" "GlowDigitTechnologiesPDFSigner.exe"

echo.
echo Application started!
echo.
pause
