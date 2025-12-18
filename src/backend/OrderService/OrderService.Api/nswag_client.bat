@echo off
set BaseUrl=http://localhost:5094
set ClientOutputPath=..\..\..\..\frontend\LeadSheetFrontend\src\app\api
set NSwagPath=%USERPROFILE%\.nuget\packages\nswag.msbuild\14.6.1\tools\Net90\dotnet-nswag.dll

echo Generating OrderService NSwag clients...
echo BaseUrl: %BaseUrl%
echo ClientOutputPath: %ClientOutputPath%
echo.

:: Check if NSwag is installed
if not exist "%NSwagPath%" (
    echo Error: NSwag.MSBuild package not found at %NSwagPath%
    echo Please install NSwag.MSBuild: dotnet add package NSwag.MSBuild
    pause
    exit /b 1
)

:: Check if OrderService is running
echo Checking if OrderService is running...
powershell -Command "try { Invoke-RestMethod -Uri '%BaseUrl%/health' -Method Get -TimeoutSec 5 | Out-Null; Write-Host 'OrderService is running' } catch { Write-Host 'Error: OrderService is not running. Please start it first.'; exit 1 }"
if %ERRORLEVEL% neq 0 (
    echo Please start OrderService first: dotnet run --project OrderService.Api.csproj
    pause
    exit /b 1
)

echo Generating order client...
dotnet %NSwagPath% run NSwagConfigs\nswag-order.json /variables:BaseUrl=%BaseUrl%,ClientOutputPath=%ClientOutputPath%
echo Done.
pause
