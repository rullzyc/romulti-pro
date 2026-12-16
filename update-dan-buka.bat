@echo off
cd /d "%~dp0"
echo [0/3] Menutup RoMultiPro.exe jika masih berjalan di tray...
taskkill /F /IM RoMultiPro.exe >nul 2>&1
timeout /t 1 /nobreak >nul
echo [1/3] Building React UI...
call npm run build:renderer
if errorlevel 1 (
  echo Build React gagal!
  pause
  exit /b 1
)
echo [2/3] Building RoMultiPro Native x64 (.NET 8 + WebView2)...
dotnet build native\RoMultiPro.csproj -c Release -o release-native --source "%~dp0native\packages"
if errorlevel 1 (
  echo Build Native C# gagal!
  pause
  exit /b 1
)
echo [3/3] Membuka RoMultiPro.exe...
start "" "%~dp0release-native\RoMultiPro.exe"
