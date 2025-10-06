@echo off
set BaseUrl=http://localhost:5085
set ClientOutputPath=..\..\..\..\frontend\LeadSheetFrontend\src\app\api
set NSwagPath=%USERPROFILE%\.nuget\packages\nswag.msbuild\14.6.1\tools\Net90\dotnet-nswag.dll

echo Generating LeadService NSwag client...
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

:: Check if LeadService is running
echo Checking if LeadService is running...
powershell -Command "try { Invoke-RestMethod -Uri '%BaseUrl%/health' -Method Get -TimeoutSec 5 | Out-Null; Write-Host 'LeadService is running' } catch { Write-Host 'Error: LeadService is not running. Please start it first.'; exit 1 }"
if %ERRORLEVEL% neq 0 (
    echo Please start LeadService first: dotnet run --project LeadService.Api.csproj
    pause
    exit /b 1
)

echo Generating leadsheet client...
dotnet "%NSwagPath%" run NSwagConfigs\nswag-leadsheet.json /variables:BaseUrl=%BaseUrl%,ClientOutputPath=%ClientOutputPath%

if %ERRORLEVEL% equ 0 (
    echo.
    echo ✅ LeadService client generated successfully!
    echo Generated file: %ClientOutputPath%\leadsheet-client.ts
) else (
    echo.
    echo ❌ Failed to generate LeadService client
)

echo.
echo Done.
pause