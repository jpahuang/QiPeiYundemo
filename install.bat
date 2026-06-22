@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion
echo ====================================================
echo  PartsMgmt SaaS Platform - One-Click Starter
echo ====================================================
echo.

REM === 1. 检查 .NET SDK ===
echo [1/4] Checking .NET 10 SDK...
where dotnet >nul 2>&1
if errorlevel 1 (
  echo   ERROR: dotnet not in PATH.
  echo   Download: https://dotnet.microsoft.com/download/dotnet/10.0
  echo   Suggest: install to D:\dotnet (not C:\Program Files\)
  pause
  exit /b 1
)
dotnet --list-sdks | findstr /R "^  10\." >nul
if errorlevel 1 (
  echo   ERROR: .NET 10 SDK required, found:
  dotnet --list-sdks
  pause
  exit /b 1
)
echo   OK

REM === 2. 检查并杀端口 5099 ===
echo [2/4] Checking port 5099...
netstat -ano | findstr :5099 | findstr LISTENING >nul
if not errorlevel 1 (
  echo   Port 5099 in use, killing old process...
  for /f "tokens=5" %%P in ('netstat -ano ^| findstr :5099 ^| findstr LISTENING') do (
    wmic process where "ProcessId=%%P" delete >nul 2>&1
  )
  timeout /t 3 /nobreak >nul
)

REM === 3. 编译 ===
echo [3/4] Building project (this takes ~15 sec first time)...
"D:\dotnet\dotnet.exe" build "%~dp0PartsMgmt.csproj" --nologo -v minimal
if errorlevel 1 (
  echo   ERROR: build failed. Check error messages above.
  pause
  exit /b 1
)
echo   OK

REM === 4. 启动 ===
echo [4/4] Starting PartsMgmt on http://localhost:5099 ...
powershell -NoProfile -Command "$psi = New-Object System.Diagnostics.ProcessStartInfo; $psi.FileName = 'D:\dotnet\dotnet.exe'; $psi.Arguments = '\"%~dp0bin\Debug\net10.0\PartsMgmt.dll\" --urls http://localhost:5099'; $psi.WorkingDirectory = '%~dp0.'; $psi.UseShellExecute = $true; $psi.CreateNoWindow = $true; $psi.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden; [System.Diagnostics.Process]::Start($psi) | Out-Null"
timeout /t 6 /nobreak >nul

echo.
echo ====================================================
echo  Verifying startup:
echo ====================================================
powershell -NoProfile -Command "try { $r = Invoke-WebRequest -Uri 'http://localhost:5099/' -UseBasicParsing -TimeoutSec 5; Write-Host ('  HTTP ' + $r.StatusCode + '  ' + $r.Content.Length + ' bytes  OK') } catch { Write-Host '  FAILED - service not responding' -ForegroundColor Red; exit 1 }"
echo.
echo  Open browser:
echo    http://localhost:5099/
echo.
echo  Default accounts (auto-seeded):
echo    admin@parts.com   / Admin123   (Admin)
echo    manager@parts.com / Manager123 (Manager)
echo    staff@parts.com   / Staff123   (Staff)
echo.
echo  Database (SQLite, auto-created + auto-seeded):
echo    %~dp0data\parts.db
echo.
echo  Press any key to close this window (service keeps running in background).
echo ====================================================
echo.
pause