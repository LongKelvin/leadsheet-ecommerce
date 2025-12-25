#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Runs .NET services locally based on profiles for development and debugging

.DESCRIPTION
    This script allows you to run specific microservices locally using predefined profiles.
    Each service runs in its own terminal window for easy debugging and monitoring.

.PARAMETER Profiles
    One or more profiles to run. Available profiles:
    - gateway: API Gateway
    - user: User Service
    - filestorage: File Storage Service
    - payment: Payment Service
    - order: Order Service
    - lead: Lead Service
    - all: All services

.EXAMPLE
    .\run-services-local.ps1 user gateway
    Runs User Service and API Gateway locally

.EXAMPLE
    .\run-services-local.ps1 all
    Runs all services locally

.EXAMPLE
    .\run-services-local.ps1 filestorage user
    Runs File Storage Service and User Service (useful for debugging file storage)
#>

param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string[]]$Profiles
)

# Define service configurations
$ServiceConfigs = @{
    "gateway" = @{
        Name = "API Gateway"
        Path = "src/backend/ApiGateway"
        Project = "ApiGateway.csproj"
        Port = 5041
        Url = "https://localhost:5041"
    }
    "user" = @{
        Name = "User Service"
        Path = "src/backend/UserService/UserService.Api"
        Project = "UserService.Api.csproj"
        Port = 5134
        Url = "https://localhost:5134"
    }
    "filestorage" = @{
        Name = "File Storage Service"
        Path = "src/backend/FileStorageService/FileStorageService.Api"
        Project = "FileStorageService.Api.csproj"
        Port = 5240
        Url = "https://localhost:5240"
    }
    "payment" = @{
        Name = "Payment Service"
        Path = "src/backend/PaymentService/PaymentService.Api"
        Project = "PaymentService.Api.csproj"
        Port = 5085
        Url = "https://localhost:5085"
    }
    "order" = @{
        Name = "Order Service"
        Path = "src/backend/OrderService/OrderService.Api"
        Project = "OrderService.Api.csproj"
        Port = 5141
        Url = "https://localhost:5141"
    }
    "lead" = @{
        Name = "Lead Service"
        Path = "src/backend/LeadService/LeadService.Api"
        Project = "LeadService.Api.csproj"
        Port = 5094
        Url = "https://localhost:5094"
    }
}

# Colors for output
$Colors = @{
    Info = "Cyan"
    Success = "Green"
    Warning = "Yellow"
    Error = "Red"
}

function Write-ColorOutput {
    param(
        [string]$Message,
        [string]$Color = "White"
    )
    Write-Host $Message -ForegroundColor $Colors[$Color]
}

function Test-ServicePath {
    param(
        [hashtable]$Config,
        [string]$ProfileName
    )
    
    $fullPath = Join-Path $PSScriptRoot "../../$($Config.Path)" 
    $projectPath = Join-Path $fullPath $Config.Project
    
    if (-not (Test-Path $projectPath)) {
        Write-ColorOutput "❌ Project not found: $projectPath" "Error"
        return $false
    }
    return $true
}

function Start-Service {
    param(
        [hashtable]$Config,
        [string]$ProfileName
    )
    
    $servicePath = Join-Path $PSScriptRoot "../../$($Config.Path)"
    $servicePath = Resolve-Path $servicePath
    
    Write-ColorOutput "🚀 Starting $($Config.Name) on port $($Config.Port)..." "Info"
    
    # Create a new PowerShell window for each service
    $startProcessArgs = @{
        FilePath = "pwsh.exe"
        ArgumentList = @(
            "-NoExit",
            "-Command",
            "& { Set-Location '$servicePath'; Write-Host '🔧 Starting $($Config.Name)...' -ForegroundColor Green; dotnet run --project '$($Config.Project)' }"
        )
        WindowStyle = "Normal"
    }
    
    try {
        $process = Start-Process @startProcessArgs -PassThru
        Write-ColorOutput "✅ $($Config.Name) started in new window (PID: $($process.Id))" "Success"
        Write-ColorOutput "🌐 Service URL: $($Config.Url)" "Info"
        return $process
    }
    catch {
        Write-ColorOutput "❌ Failed to start $($Config.Name): $($_.Exception.Message)" "Error"
        return $null
    }
}

function Show-ServiceInfo {
    param(
        [hashtable]$Config
    )
    
    Write-Host ""
    Write-ColorOutput "📋 $($Config.Name)" "Info"
    Write-ColorOutput "   Port: $($Config.Port)" "Success"
    Write-ColorOutput "   URL:  $($Config.Url)" "Success"
    Write-ColorOutput "   Path: $($Config.Path)" "Warning"
}

# Main script execution
Write-ColorOutput "🏗️  LeadSheet E-commerce Local Service Runner" "Info"
Write-ColorOutput "=============================================" "Info"

# Handle 'all' profile
if ($Profiles -contains "all") {
    $Profiles = $ServiceConfigs.Keys
    Write-ColorOutput "🔄 Running all services..." "Warning"
}

# Validate profiles
$validProfiles = @()
foreach ($profileName in $Profiles) {
    $profileName = $profileName.ToLower()
    if ($ServiceConfigs.ContainsKey($profileName)) {
        if (Test-ServicePath -Config $ServiceConfigs[$profileName] -ProfileName $profileName) {
            $validProfiles += $profileName
        }
    } else {
        Write-ColorOutput "❌ Unknown profile: $profileName" "Error"
        Write-ColorOutput "Available profiles: $($ServiceConfigs.Keys -join ', ')" "Info"
    }
}

if ($validProfiles.Count -eq 0) {
    Write-ColorOutput "❌ No valid profiles to run!" "Error"
    exit 1
}

# Show what will be started
Write-ColorOutput "`n📦 Services to start:" "Info"
foreach ($profile in $validProfiles) {
    Show-ServiceInfo -Config $ServiceConfigs[$profile]
}

# Confirm before starting
Write-Host ""
$confirmation = Read-Host "Do you want to start these services? (y/N)"
if ($confirmation -notin @('y', 'Y', 'yes', 'Yes')) {
    Write-ColorOutput "❌ Operation cancelled by user" "Warning"
    exit 0
}

# Start services
Write-ColorOutput "`n🚀 Starting services..." "Info"
$startedProcesses = @()

foreach ($profile in $validProfiles) {
    $config = $ServiceConfigs[$profile]
    $process = Start-Service -Config $config -ProfileName $profile
    if ($process) {
        $startedProcesses += @{
            Process = $process
            Config = $config
            Profile = $profile
        }
    }
    Start-Sleep -Seconds 2  # Brief delay between service starts
}

if ($startedProcesses.Count -gt 0) {
    Write-Host ""
    Write-ColorOutput "✅ Successfully started $($startedProcesses.Count) service(s)" "Success"
    Write-ColorOutput "📋 Running services:" "Info"
    
    foreach ($item in $startedProcesses) {
        Write-ColorOutput "   • $($item.Config.Name) - PID: $($item.Process.Id) - $($item.Config.Url)" "Success"
    }
    
    Write-Host ""
    Write-ColorOutput "💡 Tips:" "Info"
    Write-ColorOutput "   • Each service runs in its own window for easy debugging" "Warning"
    Write-ColorOutput "   • Close the PowerShell windows to stop the services" "Warning"
    Write-ColorOutput "   • Check the console output in each window for logs" "Warning"
    Write-ColorOutput "   • Use Ctrl+C in each window to gracefully stop services" "Warning"
    
    Write-Host ""
    Write-ColorOutput "🎯 Happy debugging!" "Success"
} else {
    Write-ColorOutput "❌ No services were started successfully!" "Error"
    exit 1
}
