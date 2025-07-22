@echo off
setlocal enabledelayedexpansion

:: LeadSheet E-commerce Local Service Runner (Batch Version)
:: This script runs .NET services locally based on profiles

echo.
echo 🏗️  LeadSheet E-commerce Local Service Runner
echo =============================================

if "%~1"=="" (
    call :show_usage
    exit /b 1
)

:: Define services (name|path|project|port)
set "services[gateway]=API Gateway|src\backend\ApiGateway|ApiGateway.csproj|5041"
set "services[user]=User Service|src\backend\UserService\UserService.Api|UserService.Api.csproj|5134"
set "services[filestorage]=File Storage Service|src\backend\FileStorageService\FileStorageService.Api|FileStorageService.Api.csproj|5240"
set "services[payment]=Payment Service|src\backend\PaymentService\PaymentService.Api|PaymentService.Api.csproj|5085"
set "services[order]=Order Service|src\backend\OrderService\OrderService.Api|OrderService.Api.csproj|5141"
set "services[lead]=Lead Service|src\backend\LeadService\LeadService.Api|LeadService.Api.csproj|5094"

set "profile_count=0"
set "valid_profiles="

:: Process arguments
:parse_args
if "%~1"=="" goto :validate_profiles
if /i "%~1"=="all" (
    set "valid_profiles=gateway user filestorage payment order lead"
    goto :start_services
)

:: Check if profile exists
call :validate_profile "%~1"
if !errorlevel! equ 0 (
    set "valid_profiles=!valid_profiles! %~1"
    set /a profile_count+=1
)

shift
goto :parse_args

:validate_profiles
if "!valid_profiles!"=="" (
    echo ❌ No valid profiles to run!
    call :show_usage
    exit /b 1
)

:start_services
echo.
echo 📦 Services to start:
for %%p in (!valid_profiles!) do (
    call :show_service_info "%%p"
)

echo.
set /p "confirm=Do you want to start these services? (y/N): "
if /i not "!confirm!"=="y" (
    echo ❌ Operation cancelled by user
    exit /b 0
)

echo.
echo 🚀 Starting services...
for %%p in (!valid_profiles!) do (
    call :start_service "%%p"
    timeout /t 2 /nobreak >nul
)

echo.
echo ✅ Successfully started services
echo.
echo 💡 Tips:
echo    • Each service runs in its own window
echo    • Close the command windows to stop the services
echo    • Use Ctrl+C in each window to gracefully stop services
echo.
echo 🎯 Happy debugging!
goto :eof

:validate_profile
set "profile=%~1"
if not defined services[%profile%] (
    echo ❌ Unknown profile: %profile%
    exit /b 1
)

:: Extract service info
for /f "tokens=1,2,3,4 delims=|" %%a in ("!services[%profile%]!") do (
    set "service_name=%%a"
    set "service_path=%%b"
    set "service_project=%%c"
    set "service_port=%%d"
)

:: Check if project exists
set "full_path=%~dp0..\..\!service_path!\!service_project!"
if not exist "!full_path!" (
    echo ❌ Project not found: !full_path!
    exit /b 1
)

exit /b 0

:start_service
set "profile=%~1"

:: Extract service info
for /f "tokens=1,2,3,4 delims=|" %%a in ("!services[%profile%]!") do (
    set "service_name=%%a"
    set "service_path=%%b"
    set "service_project=%%c"
    set "service_port=%%d"
)

set "full_path=%~dp0..\..\!service_path!"

echo 🚀 Starting !service_name! on port !service_port!...

:: Start service in new command window
start "!service_name!" cmd /k "cd /d "!full_path!" && echo 🔧 Starting !service_name!... && dotnet run --project "!service_project!""

echo ✅ !service_name! started in new window
echo 🌐 Service URL: https://localhost:!service_port!

goto :eof

:show_service_info
set "profile=%~1"

:: Extract service info
for /f "tokens=1,2,3,4 delims=|" %%a in ("!services[%profile%]!") do (
    set "service_name=%%a"
    set "service_path=%%b"
    set "service_project=%%c"
    set "service_port=%%d"
)

echo    • !service_name! - Port: !service_port! - URL: https://localhost:!service_port!
goto :eof

:show_usage
echo.
echo Usage: %~nx0 ^<profile1^> [profile2] [profile3] ...
echo.
echo Available profiles:
echo   gateway      - API Gateway (Port: 5041)
echo   user         - User Service (Port: 5134)
echo   filestorage  - File Storage Service (Port: 5240)
echo   payment      - Payment Service (Port: 5085)
echo   order        - Order Service (Port: 5141)
echo   lead         - Lead Service (Port: 5094)
echo.
echo Special profiles:
echo   all          - All services
echo.
echo Examples:
echo   %~nx0 user gateway              # Run User Service and API Gateway
echo   %~nx0 filestorage user          # Run File Storage and User Service (good for debugging)
echo   %~nx0 all                       # Run all services
echo.
goto :eof
