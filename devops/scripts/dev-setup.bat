@echo off
REM LeadSheetEcommerce Development Environment Setup for Windows
REM This script helps start infrastructure and selected services for development

setlocal enabledelayedexpansion

echo.
echo 🚀 LeadSheetEcommerce Development Environment Setup
echo.

REM Function to check if Docker is running
docker info >nul 2>&1
if %errorlevel% neq 0 (
    echo ❌ Docker is not running. Please start Docker Desktop and try again.
    exit /b 1
)
echo ✅ Docker is running

REM Main script logic
if "%1"=="infra" (
    echo ℹ️  Starting infrastructure services...
    docker compose -f docker-compose.infrastructure.yml up -d
    echo ✅ Infrastructure services started
    goto :end
)

if "%1"=="stop-infra" (
    echo ℹ️  Stopping infrastructure services...
    docker compose -f docker-compose.infrastructure.yml down
    echo ✅ Infrastructure services stopped
    goto :end
)

if "%1"=="services" (
    if "%2"=="" (
        echo ❌ Please specify profiles. Use: %0 services "user payment"
        goto :help
    )
    set "profiles=%~2"
    set "profiles=!profiles: =,!"
    echo ℹ️  Starting services with profiles: !profiles!
    docker compose -f docker-compose.services.yml --profile !profiles! up --build -d
    echo ✅ Services started
    goto :end
)

if "%1"=="stop-services" (
    echo ℹ️  Stopping all application services...
    docker compose -f docker-compose.services.yml down
    echo ✅ All application services stopped
    goto :end
)

if "%1"=="status" (
    echo ℹ️  Current running containers:
    docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"
    goto :end
)

if "%1"=="logs" (
    if "%2"=="" (
        echo ℹ️  Showing logs for all infrastructure services...
        docker compose -f docker-compose.infrastructure.yml logs -f
    ) else (
        echo ℹ️  Showing logs for service: %2
        docker compose -f docker-compose.services.yml logs -f %2
    )
    goto :end
)

if "%1"=="cleanup" (
    echo ⚠️  This will stop and remove all containers, networks, and volumes.
    set /p "confirm=Are you sure? (y/N): "
    if /i "!confirm!"=="y" (
        echo ℹ️  Cleaning up...
        docker compose -f docker-compose.services.yml down -v
        docker compose -f docker-compose.infrastructure.yml down -v
        docker system prune -f
        echo ✅ Cleanup completed
    ) else (
        echo ℹ️  Cleanup cancelled
    )
    goto :end
)

:help
echo Usage: %0 [COMMAND] [OPTIONS]
echo.
echo Commands:
echo   infra                 Start infrastructure services only
echo   stop-infra           Stop infrastructure services
echo   services [profiles]  Start application services with specified profiles
echo                        Profiles: user, payment, order, lead, filestorage, gateway
echo                        Example: %0 services "user payment"
echo   stop-services        Stop all application services
echo   status               Show running containers
echo   logs [service]       Show logs (all if no service specified)
echo   cleanup              Stop and remove all containers and volumes
echo   help                 Show this help message
echo.
echo Examples:
echo   %0 infra                           # Start only infrastructure
echo   %0 services "user payment"         # Start user and payment services
echo   %0 services "gateway user"         # Start gateway and user services
echo   %0 logs user-service               # Show logs for user service
echo.
echo Development Workflow:
echo   1. %0 infra                        # Start infrastructure
echo   2. %0 services "user payment"      # Start dependencies
echo   3. Run your active service locally via IDE
echo   4. %0 logs                         # Monitor logs

:end
endlocal
