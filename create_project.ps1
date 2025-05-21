# PowerShell script to create Lead Sheet E-Commerce project structure for .NET 10
# Creates folder structure, .NET projects, Angular frontend, DevOps files
# Installs required NuGet packages using dotnet CLI with robust path handling
# Targets .NET 10.0 (preview), falls back to .NET 9.0 if needed

# Check prerequisites
$dotnetVersion = dotnet --version
if ($dotnetVersion -notlike "10.0*") {
    Write-Warning "Expected .NET SDK 10.0 preview, found $dotnetVersion. Using net9.0 as fallback."
    $framework = "net9.0"
} else {
    $framework = "net10.0"
}

if (-not (Get-Command ng -ErrorAction SilentlyContinue)) {
    Write-Warning "Angular CLI not found. Install with: npm install -g @angular/cli"
    Write-Host "Continuing without Angular setup; manually run 'ng new' later."
    $angularCliAvailable = $false
} else {
    $angularCliAvailable = $true
}

# Ensure root directory
$rootDir = "LeadSheetEcommerce"
$rootPath = Join-Path $PWD $rootDir
if (-not (Test-Path $rootPath)) {
    New-Item -ItemType Directory -Path $rootPath -Force
}

# Create solution file
$solutionPath = Join-Path $rootPath "LeadSheetEcommerce.sln"
try {
    dotnet new sln -n LeadSheetEcommerce -o $rootPath
} catch {
    Write-Error "Failed to create solution file at ${solutionPath}: $_"
    exit 1
}

# Create src/backend directory
$backendPath = Join-Path $rootPath "src/backend"
New-Item -ItemType Directory -Path $backendPath -Force

# Function to create a microservice structure and install NuGet packages
function New-Microservice {
    param (
        [string]$serviceName,
        [string]$basePath,
        [bool]$hasDatabase = $true
    )
    $servicePath = Join-Path $basePath $serviceName
    New-Item -ItemType Directory -Path $servicePath -Force

    # Api project (webapi)
    $apiPath = Join-Path $servicePath "$serviceName.Api"
    New-Item -ItemType Directory -Path $apiPath -Force
    try {
        dotnet new webapi -n "$serviceName.Api" --no-https --framework $framework -o $apiPath
        Push-Location $apiPath
        dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --prerelease
        dotnet add package Serilog.AspNetCore --prerelease
        if ($serviceName -eq "UserService") {
            try {
                dotnet add package Microsoft.AspNetCore.OpenIddict --prerelease
            } catch {
                Write-Warning "Failed to add OpenIddict for $serviceName.Api. Add manually later."
            }
        } else {
            dotnet add package MassTransit.AspNetCore --prerelease
            dotnet add package MassTransit.RabbitMQ --prerelease
        }
        Pop-Location
    } catch {
        Write-Warning "Failed to create or configure ${apiPath}: $_"
    }
    try {
        dotnet sln $solutionPath add $apiPath
    } catch {
        Write-Warning "Failed to add $apiPath to solution: $_"
    }

    # Application project (classlib)
    $appPath = Join-Path $servicePath "$serviceName.Application"
    New-Item -ItemType Directory -Path $appPath -Force
    New-Item -ItemType Directory -Path "$appPath/Commands" -Force
    New-Item -ItemType Directory -Path "$appPath/Queries" -Force
    try {
        dotnet new classlib -n "$serviceName.Application" --framework $framework -o $appPath
        Push-Location $appPath
        dotnet add package MediatR --prerelease
        dotnet add package FluentValidation --prerelease
        Pop-Location
    } catch {
        Write-Warning "Failed to create or configure ${appPath}: $_"
    }
    try {
        dotnet sln $solutionPath add $appPath
    } catch {
        Write-Warning "Failed to add $appPath to solution: $_"
    }

    # Infrastructure project (classlib)
    $infraPath = Join-Path $servicePath "$serviceName.Infrastructure"
    New-Item -ItemType Directory -Path $infraPath -Force
    try {
        dotnet new classlib -n "$serviceName.Infrastructure" --framework $framework -o $infraPath
        if ($hasDatabase) {
            Push-Location $infraPath
            dotnet add package Microsoft.EntityFrameworkCore --prerelease
            dotnet add package Microsoft.EntityFrameworkCore.Design --prerelease
            dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL --prerelease
            if ($serviceName -eq "UserService") {
                dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore --prerelease
                try {
                    dotnet add package OpenIddict.EntityFrameworkCore --prerelease
                } catch {
                    Write-Warning "Failed to add OpenIddict.EntityFrameworkCore for $serviceName.Infrastructure. Add manually later."
                }
            }
            Pop-Location
        }
    } catch {
        Write-Warning "Failed to create or configure ${infraPath}: $_"
    }
    try {
        dotnet sln $solutionPath add $infraPath
    } catch {
        Write-Warning "Failed to add $infraPath to solution: $_"
    }

    # Domain project (classlib)
    $domainPath = Join-Path $servicePath "$serviceName.Domain"
    New-Item -ItemType Directory -Path $domainPath -Force
    try {
        dotnet new classlib -n "$serviceName.Domain" --framework $framework -o $domainPath
    } catch {
        Write-Warning "Failed to create ${domainPath}: $_"
    }
    try {
        dotnet sln $solutionPath add $domainPath
    } catch {
        Write-Warning "Failed to add $domainPath to solution: $_"
    }

    # Tests project (xunit)
    $testsPath = Join-Path $servicePath "$serviceName.Tests"
    New-Item -ItemType Directory -Path $testsPath -Force
    try {
        dotnet new xunit -n "$serviceName.Tests" --framework $framework -o $testsPath
        Push-Location $testsPath
        dotnet add package Moq --prerelease
        dotnet add package Microsoft.EntityFrameworkCore.InMemory --prerelease
        Pop-Location
    } catch {
        Write-Warning "Failed to create or configure ${testsPath}: $_"
    }
    try {
        dotnet sln $solutionPath add $testsPath
    } catch {
        Write-Warning "Failed to add $testsPath to solution: $_"
    }

    # Dockerfile
    New-Item -ItemType File -Path (Join-Path $servicePath "Dockerfile") -Force
}

# Create microservices
$services = @(
    @{ Name = "UserService"; HasDatabase = $true },
    @{ Name = "LeadService"; HasDatabase = $true },
    @{ Name = "OrderService"; HasDatabase = $true },
    @{ Name = "PaymentService"; HasDatabase = $true },
    @{ Name = "FileStorageService"; HasDatabase = $false }
)
foreach ($service in $services) {
    New-Microservice -serviceName $service.Name -basePath $backendPath -hasDatabase $service.HasDatabase
}

# Create ApiGateway
$apiGatewayPath = Join-Path $backendPath "ApiGateway"
New-Item -ItemType Directory -Path $apiGatewayPath -Force
try {
    dotnet new webapi -n ApiGateway --no-https --framework $framework -o $apiGatewayPath
    Push-Location $apiGatewayPath
    dotnet add package Ocelot --prerelease
    dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --prerelease
    dotnet add package Serilog.AspNetCore --prerelease
    New-Item -ItemType File -Path "Ocelot.json" -Force
    Pop-Location
} catch {
    Write-Warning "Failed to create or configure ${apiGatewayPath}: $_"
}
try {
    dotnet sln $solutionPath add $apiGatewayPath
} catch {
    Write-Warning "Failed to add $apiGatewayPath to solution: $_"
}
New-Item -ItemType File -Path (Join-Path $apiGatewayPath "Dockerfile") -Force

# Create Shared project
$sharedPath = Join-Path $backendPath "Shared"
New-Item -ItemType Directory -Path $sharedPath -Force
New-Item -ItemType Directory -Path "$sharedPath/Messaging/Events" -Force
New-Item -ItemType Directory -Path "$sharedPath/Messaging/Interfaces" -Force
New-Item -ItemType Directory -Path "$sharedPath/Logging" -Force
New-Item -ItemType Directory -Path "$sharedPath/Telemetry" -Force
try {
    dotnet new classlib -n Shared --framework $framework -o $sharedPath
    Push-Location $sharedPath
    dotnet add package MassTransit --prerelease
    dotnet add package MassTransit.RabbitMQ --prerelease
    dotnet add package Serilog --prerelease
    dotnet add package OpenTelemetry --prerelease
    dotnet add package OpenTelemetry.Extensions.Hosting --prerelease
    Pop-Location
} catch {
    Write-Warning "Failed to create or configure ${sharedPath}: $_"
}
try {
    dotnet sln $solutionPath add $sharedPath
} catch {
    Write-Warning "Failed to add $sharedPath to solution: $_"
}

# Create frontend (Angular)
$frontendPath = Join-Path $rootPath "src/frontend/LeadSheetFrontend"
New-Item -ItemType Directory -Path $frontendPath -Force
if ($angularCliAvailable) {
    try {
        Push-Location $frontendPath
        ng new LeadSheetFrontend --style=css --routing=true --skip-git --skip-tests --force
        npm install tailwindcss@latest postcss@latest autoprefixer@latest --save-dev
        npx tailwindcss init
        New-Item -ItemType File -Path "Dockerfile" -Force
        Pop-Location
    } catch {
        Write-Warning "Failed to create Angular frontend at ${frontendPath}: $_"
        Write-Host "Manually run 'ng new LeadSheetFrontend' and Tailwind setup later."
    }
} else {
    Write-Host "Skipping Angular setup due to missing Angular CLI."
}

# Create tests directory
$testsPath = Join-Path $rootPath "src/tests/e2e-tests"
New-Item -ItemType Directory -Path $testsPath -Force

# Create devops directory and files
$devopsPath = Join-Path $rootPath "devops"
New-Item -ItemType Directory -Path $devopsPath -Force
New-Item -ItemType File -Path (Join-Path $devopsPath "docker-compose.yml") -Force
New-Item -ItemType Directory -Path "$devopsPath/.github/workflows" -Force
New-Item -ItemType File -Path "$devopsPath/.github/workflows/ci-cd.yml" -Force
New-Item -ItemType Directory -Path "$devopsPath/scripts" -Force
New-Item -ItemType File -Path "$devopsPath/scripts/setup-db.sql" -Force
New-Item -ItemType File -Path "$devopsPath/scripts/deploy.sh" -Force

# Create root files
New-Item -ItemType File -Path (Join-Path $rootPath "README.md") -Force
New-Item -ItemType File -Path (Join-Path $rootPath ".gitignore") -Force -Value @"
# .NET
bin/
obj/
*.csproj.user

# Angular
node_modules/
dist/
"@

Write-Host "Project structure and NuGet packages for .NET 10 created in $rootPath"
Write-Host "Check warnings for any failed steps and manually resolve as needed."