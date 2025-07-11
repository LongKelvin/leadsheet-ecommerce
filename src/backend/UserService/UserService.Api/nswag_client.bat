@echo off
set BaseUrl=https://localhost:5001
set ClientOutputPath=ClientApp/src/app/api
set NSwagPath=%USERPROFILE%\.nuget\packages\nswag.msbuild\14.0.7\tools\Net90\dotnet-nswag.dll

echo Generating NSwag clients...
dotnet %NSwagPath% run NSwagConfigs\nswag-auth.json /variables:BaseUrl=%BaseUrl%,ClientOutputPath=%ClientOutputPath%
dotnet %NSwagPath% run NSwagConfigs\nswag-user.json /variables:BaseUrl=%BaseUrl%,ClientOutputPath=%ClientOutputPath%
echo Done.


