@echo off
echo Closing any running instances...
taskkill /F /IM GlowDigitTechnologiesPDFSigner.exe 2>nul

echo.
echo Running latest build from:
echo %~dp0bin\Release\net8.0-windows10.0.19041.0\win-x64\publish\GlowDigitTechnologiesPDFSigner.exe
echo.

cd /d "%~dp0bin\Release\net8.0-windows10.0.19041.0\win-x64\publish"
start "" "GlowDigitTechnologiesPDFSigner.exe"

echo.
echo Application started!
pause
