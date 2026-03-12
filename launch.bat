@echo off
chcp 65001 >nul
cls

echo.
echo ============================================================================
echo                     TB ANTI-CHEAT - LAUNCHER
echo                     FACEIT-style Anti-Cheat
echo ============================================================================
echo.

:MENU
echo.
echo ===========================================================================
echo                           MAIN MENU
echo ===========================================================================
echo.
echo   1. Run GUI Anti-Cheat
echo   2. Run CS2 Server with Plugin
echo   3. Open Web Panel (in browser)
echo   4. Show Project Info
echo   5. Exit
echo.
echo ===========================================================================
echo.
set /p choice=Select action (1-5): 

if "%choice%"=="1" goto LAUNCH_GUI
if "%choice%"=="2" goto LAUNCH_SERVER
if "%choice%"=="3" goto OPEN_WEBPANEL
if "%choice%"=="4" goto SHOW_INFO
if "%choice%"=="5" goto EXIT

echo Invalid choice, try again.
goto MENU

:LAUNCH_GUI
echo.
echo [LAUNCHER] Starting GUI Anti-Cheat...
echo.
cd GUI\bin\Release\net8.0-windows
start TBAntiCheat.exe
echo [LAUNCHER] Anti-Cheat started!
echo.
pause
goto MENU

:LAUNCH_SERVER
echo.
echo [LAUNCHER] Starting CS2 Server...
echo.
echo To start the server use:
echo   .\srcds_run -game csgo +map de_mirage +maxplayers_override 16
echo.
echo Anti-Cheat plugin will load automatically if installed correctly.
echo.
pause
goto MENU

:OPEN_WEBPANEL
echo.
echo [LAUNCHER] Opening Web Panel...
echo.
echo URL: http://localhost:8080
echo Default password: admin
echo.
start http://localhost:8080
echo.
echo Note: Web Panel only works when CS2 server is running.
echo.
pause
goto MENU

:SHOW_INFO
echo.
echo ============================================================================
echo                         PROJECT INFORMATION
echo ============================================================================
echo.
echo Name:         TB Anti-Cheat
echo Version:      0.7.0
echo Author:       Killer_bigpoint
echo Platform:     Counter-Strike 2
echo Framework:    CounterStrikeSharp + .NET 8.0
echo.
echo Anti-Cheat Modules:
echo    - Aimbot
echo    - BunnyHop
echo    - Triggerbot
echo    - Spinbot
echo    - NoRecoil
echo    - Wallbang
echo    - RapidFire
echo    - UntrustedAngles
echo.
echo Web Panel:
echo    - Dashboard with statistics
echo    - Player monitoring
echo    - Detection and ban history
echo    - Module configuration
echo.
echo GitHub: https://github.com/killerbigpoint/cs2-anticheat
echo.
pause
goto MENU

:EXIT
echo.
echo Goodbye!
timeout /t 2 >nul
exit
