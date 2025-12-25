@echo off

set "BaseUrl=https://localhost:5001"
set "ClientOutputPath=C:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\frontend\LeadSheetFrontend\src\app\api"
set "NSwagPath=C:\nswag\Net90\dotnet-nswag.dll"

echo Generating Auth API client...
dotnet "%NSwagPath%" run "NSwagConfigs\nswag-auth.json" /variables:BaseUrl="%BaseUrl%",ClientOutputPath="%ClientOutputPath%"

echo Generating User API client...
dotnet "%NSwagPath%" run "NSwagConfigs\nswag-user.json" /variables:BaseUrl="%BaseUrl%",ClientOutputPath="%ClientOutputPath%"

echo Done!
pause