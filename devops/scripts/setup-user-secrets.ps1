<#
.SYNOPSIS
    Centralized User Secrets Setup for All Services
    
.DESCRIPTION
    Loads secrets from .env file and configures dotnet user-secrets for specified services.
    Automatically detects which secrets belong to which service based on key prefixes.
    
.PARAMETER EnvFile
    Path to the .env file to load secrets from. Defaults to devops/.env.local
    
.PARAMETER Services
    Array of service names to configure. Valid values: UserService, FileStorageService, LeadService, OrderService, PaymentService
    If not specified, configures all services.
    
.EXAMPLE
    .\setup-user-secrets.ps1
    Configures all services using devops/.env.local
    
.EXAMPLE
    .\setup-user-secrets.ps1 -EnvFile "devops/.env.production" -Services @("UserService", "PaymentService")
    Configures only UserService and PaymentService using production env file
#>

param(
    [string]$EnvFile = "devops/.env.local",
    [string[]]$Services = @()
)

$ErrorActionPreference = "Stop"

# Service configuration mapping
$serviceConfig = @{
    UserService = @{
        ProjectPath = "src/backend/UserService/UserService.Api"
        Secrets = @(
            @{ Key = "ConnectionStrings:UserDbContext"; EnvVar = "ConnectionStrings__UserDbContext" }
            @{ Key = "Seed:AdminEmail"; EnvVar = "Seed__AdminEmail" }
            @{ Key = "Seed:AdminPassword"; EnvVar = "Seed__AdminPassword" }
            @{ Key = "Seed:TestEmail"; EnvVar = "Seed__TestEmail" }
            @{ Key = "Seed:TestPassword"; EnvVar = "Seed__TestPassword" }
            @{ Key = "OpenIddict:ClientSecret"; EnvVar = "OpenIddict__ClientSecret" }
            @{ Key = "EmailSettings:SmtpHost"; EnvVar = "EmailSettings__SmtpHost" }
            @{ Key = "EmailSettings:SmtpPort"; EnvVar = "EmailSettings__SmtpPort" }
            @{ Key = "EmailSettings:SmtpUsername"; EnvVar = "EmailSettings__SmtpUsername" }
            @{ Key = "EmailSettings:SmtpPassword"; EnvVar = "EmailSettings__SmtpPassword" }
            @{ Key = "EmailSettings:FromEmail"; EnvVar = "EmailSettings__FromEmail" }
            @{ Key = "EmailSettings:FromName"; EnvVar = "EmailSettings__FromName" }
            @{ Key = "Authentication:Google:ClientId"; EnvVar = "Authentication__Google__ClientId" }
            @{ Key = "Authentication:Google:ClientSecret"; EnvVar = "Authentication__Google__ClientSecret" }
            @{ Key = "Redis:ConnectionString"; EnvVar = "Redis__ConnectionString" }
            @{ Key = "RabbitMq:HostName"; EnvVar = "RabbitMq__Host" }
            @{ Key = "RabbitMq:Port"; EnvVar = "RabbitMq__Port" }
            @{ Key = "RabbitMq:UserName"; EnvVar = "RabbitMq__User" }
            @{ Key = "RabbitMq:Password"; EnvVar = "RabbitMq__Pass" }
            @{ Key = "FileStorageService:BaseUrl"; EnvVar = "FileStorageService__BaseUrl" }
            @{ Key = "FileStorageService:ServiceToken"; EnvVar = "FileStorageService__ServiceToken" }
        )
    }
    FileStorageService = @{
        ProjectPath = "src/backend/FileStorageService/FileStorageService.Api"
        Secrets = @(
            @{ Key = "Database:ConnectionString"; EnvVar = "ConnectionStrings__FileDbContext" }
            @{ Key = "Storage:Endpoint"; EnvVar = "MINIO_ENDPOINT" }
            @{ Key = "Storage:AccessKey"; EnvVar = "MINIO_ROOT_USER" }
            @{ Key = "Storage:SecretKey"; EnvVar = "MINIO_ROOT_PASSWORD" }
            @{ Key = "Storage:Bucket"; EnvVar = "MINIO_BUCKET_NAME" }
            @{ Key = "MessageBus:Provider"; EnvVar = "MESSAGEBUS_PROVIDER" }
            @{ Key = "RABBITMQ_HOST"; EnvVar = "RABBITMQ_HOST" }
            @{ Key = "RABBITMQ_PORT"; EnvVar = "RABBITMQ_PORT" }
            @{ Key = "RABBITMQ_USER"; EnvVar = "RABBITMQ_USER" }
            @{ Key = "RABBITMQ_PASS"; EnvVar = "RABBITMQ_PASS" }
            @{ Key = "RABBITMQ_VIRTUALHOST"; EnvVar = "RABBITMQ_VIRTUALHOST" }
        )
    }
    LeadService = @{
        ProjectPath = "src/backend/LeadService/LeadService.Api"
        Secrets = @(
            @{ Key = "ConnectionStrings:UserDbContext"; EnvVar = "ConnectionStrings__LeadDbContext" }
            @{ Key = "Redis:ConnectionString"; EnvVar = "Redis__ConnectionString" }
            @{ Key = "MessageBus:Provider"; EnvVar = "MESSAGEBUS_PROVIDER" }
            @{ Key = "RabbitMq:HostName"; EnvVar = "RabbitMq__Host" }
            @{ Key = "RabbitMq:Port"; EnvVar = "RabbitMq__Port" }
            @{ Key = "RabbitMq:UserName"; EnvVar = "RabbitMq__User" }
            @{ Key = "RabbitMq:Password"; EnvVar = "RabbitMq__Pass" }
            @{ Key = "SheetProcessing:HostName"; EnvVar = "RabbitMq__Host" }
            @{ Key = "SheetProcessing:Port"; EnvVar = "RabbitMq__Port" }
            @{ Key = "SheetProcessing:UserName"; EnvVar = "RabbitMq__User" }
            @{ Key = "SheetProcessing:Password"; EnvVar = "RabbitMq__Pass" }
            @{ Key = "Storage:BucketName"; EnvVar = "MINIO_BUCKET_NAME" }
            @{ Key = "Storage:PublicEndpoint"; EnvVar = "MINIO_PUBLIC_ENDPOINT" }
            @{ Key = "FileStorageService:BaseUrl"; EnvVar = "FileStorageService__BaseUrl" }
            @{ Key = "FileStorageService:ServiceToken"; EnvVar = "FileStorageService__ServiceToken" }
        )
    }
    OrderService = @{
        ProjectPath = "src/backend/OrderService/OrderService.Api"
        Secrets = @(
            @{ Key = "ConnectionStrings:OrderDbContext"; EnvVar = "ConnectionStrings__OrderDbContext" }
            @{ Key = "MessageBus:Provider"; EnvVar = "MESSAGEBUS_PROVIDER" }
            @{ Key = "RabbitMQ:HostName"; EnvVar = "RabbitMq__Host" }
            @{ Key = "RabbitMQ:Port"; EnvVar = "RabbitMq__Port" }
            @{ Key = "RabbitMQ:UserName"; EnvVar = "RabbitMq__User" }
            @{ Key = "RabbitMQ:Password"; EnvVar = "RabbitMq__Pass" }
            @{ Key = "Services:LeadService:BaseUrl"; EnvVar = "LeadService__BaseUrl" }
            @{ Key = "Services:UserService:BaseUrl"; EnvVar = "UserService__BaseUrl" }
            @{ Key = "Services:PaymentService:BaseUrl"; EnvVar = "PaymentService__BaseUrl" }
            @{ Key = "Authentication:Authority"; EnvVar = "OIDC_AUTHORITY" }
        )
    }
    PaymentService = @{
        ProjectPath = "src/backend/PaymentService/PaymentService.Api"
        Secrets = @(
            @{ Key = "ConnectionStrings:PaymentDbContext"; EnvVar = "ConnectionStrings__PaymentDbContext" }
            @{ Key = "MessageBus:Provider"; EnvVar = "MESSAGEBUS_PROVIDER" }
            @{ Key = "Stripe:SecretKey"; EnvVar = "STRIPE_SECRET_KEY" }
            @{ Key = "Stripe:PublishableKey"; EnvVar = "STRIPE_PUBLISHABLE_KEY" }
            @{ Key = "Stripe:WebhookSecret"; EnvVar = "STRIPE_WEBHOOK_SECRET" }
            @{ Key = "RabbitMQ:HostName"; EnvVar = "RabbitMq__Host" }
            @{ Key = "RabbitMQ:Port"; EnvVar = "RabbitMq__Port" }
            @{ Key = "RabbitMQ:UserName"; EnvVar = "RabbitMq__User" }
            @{ Key = "RabbitMQ:Password"; EnvVar = "RabbitMq__Pass" }
            @{ Key = "Redis:ConnectionString"; EnvVar = "Redis__ConnectionString" }
            @{ Key = "Authentication:Authority"; EnvVar = "OIDC_AUTHORITY" }
        )
    }
    SheetImageProcessingService = @{
        ProjectPath = "src/backend/SheetImageProcessingService/SheetImageProcessingService.Host"
        Secrets = @(
            @{ Key = "Storage:Provider"; EnvVar = "SheetImageProcessing__Storage__Provider" }
            @{ Key = "MessageBus:Provider"; EnvVar = "MESSAGEBUS_PROVIDER" }
            @{ Key = "Storage:Minio:Endpoint"; EnvVar = "MINIO_ENDPOINT" }
            @{ Key = "Storage:Minio:AccessKey"; EnvVar = "MINIO_ROOT_USER" }
            @{ Key = "Storage:Minio:SecretKey"; EnvVar = "MINIO_ROOT_PASSWORD" }
            @{ Key = "RabbitMQ:HostName"; EnvVar = "RabbitMq__Host" }
            @{ Key = "RabbitMQ:Port"; EnvVar = "RabbitMq__Port" }
            @{ Key = "RabbitMQ:UserName"; EnvVar = "RabbitMq__User" }
            @{ Key = "RabbitMQ:Password"; EnvVar = "RabbitMq__Pass" }
            @{ Key = "Processing:BucketName"; EnvVar = "MINIO_BUCKET_NAME" }
        )
    }
    FileDeliveryService = @{
        ProjectPath = "src/backend/FileDeliveryService/FileDeliveryService.Api"
        Secrets = @(
            @{ Key = "ConnectionStrings:DeliveryDbContext"; EnvVar = "ConnectionStrings__DeliveryDbContext" }
            @{ Key = "MessageBus:Provider"; EnvVar = "MESSAGEBUS_PROVIDER" }
            @{ Key = "RabbitMQ:HostName"; EnvVar = "RabbitMq__Host" }
            @{ Key = "RabbitMQ:Port"; EnvVar = "RabbitMq__Port" }
            @{ Key = "RabbitMQ:UserName"; EnvVar = "RabbitMq__User" }
            @{ Key = "RabbitMQ:Password"; EnvVar = "RabbitMq__Pass" }
            @{ Key = "Storage:Endpoint"; EnvVar = "MINIO_ENDPOINT" }
            @{ Key = "Storage:AccessKey"; EnvVar = "MINIO_ROOT_USER" }
            @{ Key = "Storage:SecretKey"; EnvVar = "MINIO_ROOT_PASSWORD" }
            @{ Key = "Storage:Bucket"; EnvVar = "MINIO_BUCKET_NAME" }
            @{ Key = "Services:LeadService:BaseUrl"; EnvVar = "LeadService__BaseUrl" }
            @{ Key = "Delivery:BaseDownloadUrl"; EnvVar = "DOWNLOAD_BASE_URL" }
            @{ Key = "Delivery:TokenValidityHours"; EnvVar = "PRESIGNED_URL_EXPIRATION_HOURS" }
            @{ Key = "Delivery:RedirectTtlMinutes"; EnvVar = "DOWNLOAD_REDIRECT_URL_TTL_MINUTES" }
            @{ Key = "Authentication:Authority"; EnvVar = "OIDC_AUTHORITY" }
        )
    }
    NotificationService = @{
        ProjectPath = "src/backend/NotificationService/NotificationService.Api"
        Secrets = @(
            @{ Key = "ConnectionStrings:NotificationDbContext"; EnvVar = "ConnectionStrings__NotificationDbContext" }
            @{ Key = "MessageBus:Provider"; EnvVar = "MESSAGEBUS_PROVIDER" }
            @{ Key = "RabbitMQ:HostName"; EnvVar = "RabbitMq__Host" }
            @{ Key = "RabbitMQ:Port"; EnvVar = "RabbitMq__Port" }
            @{ Key = "RabbitMQ:UserName"; EnvVar = "RabbitMq__User" }
            @{ Key = "RabbitMQ:Password"; EnvVar = "RabbitMq__Pass" }
            @{ Key = "Email:Mode"; EnvVar = "SMTP_MODE" }
            @{ Key = "Email:BaseDownloadUrl"; EnvVar = "DOWNLOAD_BASE_URL" }
            @{ Key = "Email:SupportEmail"; EnvVar = "EMAIL_SUPPORT" }
            @{ Key = "Smtp:Host"; EnvVar = "SMTP_HOST" }
            @{ Key = "Smtp:Port"; EnvVar = "SMTP_PORT" }
            @{ Key = "Smtp:Username"; EnvVar = "SMTP_USER" }
            @{ Key = "Smtp:Password"; EnvVar = "SMTP_PASSWORD" }
            @{ Key = "Smtp:FromEmail"; EnvVar = "SMTP_FROM_EMAIL" }
            @{ Key = "Smtp:FromName"; EnvVar = "SMTP_FROM_NAME" }
        )
    }
}

# Resolve repository root (script is in devops/scripts/)
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent (Split-Path -Parent $scriptDir)

# Resolve env file path
$envFilePath = Join-Path $repoRoot $EnvFile
if (-not (Test-Path $envFilePath)) {
    Write-Error "Environment file not found: $envFilePath"
    exit 1
}

Write-Host "`n==================================================================" -ForegroundColor Cyan
Write-Host "  User Secrets Setup - LeadSheet E-Commerce" -ForegroundColor Cyan
Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host "Env File: $envFilePath" -ForegroundColor Yellow

# Load environment variables from file
Write-Host "`nLoading environment variables..." -ForegroundColor Yellow
$envVars = @{}
Get-Content $envFilePath | ForEach-Object {
    $line = $_.Trim()
    if ($line -and -not $line.StartsWith("#")) {
        if ($line -match "^([^=]+)=(.*)$") {
            $key = $matches[1].Trim()
            $value = $matches[2].Trim()
            # Remove quotes if present
            $value = $value -replace '^["'']|["'']$', ''
            $envVars[$key] = $value
        }
    }
}
Write-Host "Loaded $($envVars.Count) environment variables" -ForegroundColor Green

# Build connection strings from individual components
$envVars["ConnectionStrings__UserDbContext"] = "Host=$($envVars['POSTGRES_HOST']);Port=$($envVars['POSTGRES_PORT']);Database=$($envVars['USER_DB_NAME']);Username=$($envVars['POSTGRES_USER']);Password=$($envVars['POSTGRES_PASSWORD'])"
$envVars["ConnectionStrings__FileDbContext"] = "Host=$($envVars['POSTGRES_HOST']);Port=$($envVars['POSTGRES_PORT']);Database=$($envVars['FILE_DB_NAME']);Username=$($envVars['POSTGRES_USER']);Password=$($envVars['POSTGRES_PASSWORD'])"
$envVars["ConnectionStrings__LeadDbContext"] = "Host=$($envVars['POSTGRES_HOST']);Port=$($envVars['POSTGRES_PORT']);Database=$($envVars['LEAD_DB_NAME']);Username=$($envVars['POSTGRES_USER']);Password=$($envVars['POSTGRES_PASSWORD'])"
$envVars["ConnectionStrings__OrderDbContext"] = "Host=$($envVars['POSTGRES_HOST']);Port=$($envVars['POSTGRES_PORT']);Database=$($envVars['ORDER_DB_NAME']);Username=$($envVars['POSTGRES_USER']);Password=$($envVars['POSTGRES_PASSWORD'])"
$envVars["ConnectionStrings__PaymentDbContext"] = "Host=$($envVars['POSTGRES_HOST']);Port=$($envVars['POSTGRES_PORT']);Database=$($envVars['PAYMENT_DB_NAME']);Username=$($envVars['POSTGRES_USER']);Password=$($envVars['POSTGRES_PASSWORD'])"

# Build Redis connection string (no password in dev)
$envVars["Redis__ConnectionString"] = "$($envVars['REDIS_HOST']):$($envVars['REDIS_PORT'])"

# Determine which services to configure
$servicesToConfigure = if ($Services.Count -eq 0) { $serviceConfig.Keys } else { $Services }

# Configure each service
foreach ($serviceName in $servicesToConfigure) {
    if (-not $serviceConfig.ContainsKey($serviceName)) {
        Write-Warning "Unknown service: $serviceName (skipping)"
        continue
    }
    
    $config = $serviceConfig[$serviceName]
    $projectPath = Join-Path $repoRoot $config.ProjectPath
    
    if (-not (Test-Path $projectPath)) {
        Write-Warning "Project path not found: $projectPath (skipping $serviceName)"
        continue
    }
    
    Write-Host "`n------------------------------------------------------------------" -ForegroundColor Cyan
    Write-Host "  Configuring: $serviceName" -ForegroundColor Cyan
    Write-Host "------------------------------------------------------------------" -ForegroundColor Cyan
    Write-Host "Project: $projectPath" -ForegroundColor Gray
    
    # Change to project directory
    Push-Location $projectPath
    
    try {
        # Initialize user secrets
        Write-Host "`nInitializing user secrets..." -ForegroundColor Yellow
        dotnet user-secrets init | Out-Null
        
        # Set each secret
        $successCount = 0
        $skipCount = 0
        
        foreach ($secret in $config.Secrets) {
            $secretKey = $secret.Key
            $envVarName = $secret.EnvVar
            
            if ($envVars.ContainsKey($envVarName)) {
                $secretValue = $envVars[$envVarName]
                
                if ([string]::IsNullOrWhiteSpace($secretValue)) {
                    Write-Host "  [SKIP] $secretKey (empty value)" -ForegroundColor DarkGray
                    $skipCount++
                } else {
                    dotnet user-secrets set $secretKey $secretValue | Out-Null
                    Write-Host "  [OK] $secretKey" -ForegroundColor Green
                    $successCount++
                }
            } else {
                Write-Host "  [MISS] $secretKey (env var '$envVarName' not found)" -ForegroundColor Yellow
                $skipCount++
            }
        }
        
        Write-Host "`nConfigured $successCount secrets for $serviceName" -ForegroundColor Green
        if ($skipCount -gt 0) {
            Write-Host "Skipped $skipCount secrets (missing or empty)" -ForegroundColor Yellow
        }
    }
    finally {
        Pop-Location
    }
}

Write-Host "`n==================================================================" -ForegroundColor Cyan
Write-Host "  User Secrets Setup Complete!" -ForegroundColor Cyan
Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host "`nYou can now run services with: dotnet run" -ForegroundColor Green
Write-Host "Secrets are stored securely in your user profile." -ForegroundColor Gray
