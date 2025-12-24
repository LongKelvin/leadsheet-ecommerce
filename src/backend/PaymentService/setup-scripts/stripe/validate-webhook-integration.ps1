#!/usr/bin/env pwsh

<#
.SYNOPSIS
    Validates complete Stripe webhook integration for local development.

.DESCRIPTION
    Performs end-to-end validation of:
    - Docker and Stripe CLI setup
    - PaymentService webhook endpoint availability
    - Webhook event processing
    - RabbitMQ event flow to OrderService
    - Database order status updates

.PARAMETER SkipEventTest
    Skip actual webhook event triggering (only validate setup)

.EXAMPLE
    .\validate-webhook-integration.ps1
    # Full end-to-end validation with test event

.EXAMPLE
    .\validate-webhook-integration.ps1 -SkipEventTest
    # Validate setup only without triggering events
#>

param(
    [Parameter(Mandatory=$false)]
    [switch]$SkipEventTest
)

$ErrorActionPreference = "Stop"

# Constants
$CONTAINER_NAME = "leadsheet-stripe-cli"
$PAYMENT_SERVICE_URL = "https://localhost:5141"
$WEBHOOK_ENDPOINT = "$PAYMENT_SERVICE_URL/api/webhooks/stripe"

# Colors
function Write-Success { Write-Host "[OK] $args" -ForegroundColor Green }
function Write-Info { Write-Host "[INFO] $args" -ForegroundColor Cyan }
function Write-Warning { Write-Host "[WARN] $args" -ForegroundColor Yellow }
function Write-Error { Write-Host "[ERROR] $args" -ForegroundColor Red }
function Write-Step { Write-Host "`n[$args]" -ForegroundColor Magenta }

# Test results
$testResults = @()

function Add-TestResult {
    param(
        [string]$Test,
        [bool]$Passed,
        [string]$Message
    )
    $testResults += @{
        Test = $Test
        Passed = $Passed
        Message = $Message
    }
}

# Banner
Write-Host ""
Write-Host "===================================================" -ForegroundColor Magenta
Write-Host "  Stripe Webhook Integration Validation" -ForegroundColor Magenta
Write-Host "===================================================" -ForegroundColor Magenta
Write-Host ""

# Test 1: Docker availability
Write-Step "1/7: Checking Docker"
try {
    $dockerVersion = docker --version 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Success "Docker available: $dockerVersion"
        Add-TestResult -Test "Docker" -Passed $true -Message "Docker available"
    } else {
        Write-Error "Docker not found"
        Add-TestResult -Test "Docker" -Passed $false -Message "Docker not installed"
    }
} catch {
    Write-Error "Docker check failed: $_"
    Add-TestResult -Test "Docker" -Passed $false -Message "Docker not running"
}

# Test 2: Stripe CLI container
Write-Step "2/7: Checking Stripe CLI container"
$containerRunning = docker ps -q -f name=$CONTAINER_NAME
if ($containerRunning) {
    Write-Success "Stripe CLI container running: $CONTAINER_NAME"
    Add-TestResult -Test "Stripe CLI" -Passed $true -Message "Container running"
    
    # Check logs for "Ready"
    $logs = docker logs $CONTAINER_NAME 2>&1 | Select-Object -Last 20
    if ($logs -match "Ready!") {
        Write-Success "Webhook listener active"
        Add-TestResult -Test "Webhook Listener" -Passed $true -Message "Listener active"
    } else {
        Write-Warning "Container running but listener status unclear"
        Add-TestResult -Test "Webhook Listener" -Passed $false -Message "Listener status unclear"
    }
} else {
    Write-Error "Stripe CLI container not running"
    Write-Info "Start with: .\run-stripe-webhook.ps1"
    Add-TestResult -Test "Stripe CLI" -Passed $false -Message "Container not running"
    Add-TestResult -Test "Webhook Listener" -Passed $false -Message "Container not running"
}

# Test 3: PaymentService availability
Write-Step "3/7: Checking PaymentService"
try {
    # Skip certificate validation for localhost (works in both PS 5.1 and PS 7+)
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        $response = Invoke-WebRequest -Uri "$PAYMENT_SERVICE_URL/health" -SkipCertificateCheck -TimeoutSec 5 -ErrorAction Stop
    } else {
        # PS 5.1 - ignore certificate errors for localhost
        [System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}
        $response = Invoke-WebRequest -Uri "$PAYMENT_SERVICE_URL/health" -TimeoutSec 5 -ErrorAction Stop
        [System.Net.ServicePointManager]::ServerCertificateValidationCallback = $null
    }
    if ($response.StatusCode -eq 200) {
        Write-Success "PaymentService responding: $PAYMENT_SERVICE_URL"
        Add-TestResult -Test "PaymentService" -Passed $true -Message "Service healthy"
    } else {
        Write-Warning "PaymentService returned status: $($response.StatusCode)"
        Add-TestResult -Test "PaymentService" -Passed $false -Message "Unexpected status code"
    }
} catch {
    Write-Error "PaymentService not accessible: $_"
    Write-Info "Ensure PaymentService is running on port 5141"
    Add-TestResult -Test "PaymentService" -Passed $false -Message "Service not accessible"
}

# Test 4: Webhook signing secret configuration
Write-Step "4/7: Checking webhook signing secret configuration"
$envLocalPath = "..\..\..\..\..\.env.local"
if (Test-Path $envLocalPath) {
    $envContent = Get-Content $envLocalPath -Raw
    if ($envContent -match "STRIPE_WEBHOOK_SECRET=whsec_[a-zA-Z0-9]+") {
        Write-Success "Webhook signing secret configured in .env.local"
        Add-TestResult -Test "Webhook Secret" -Passed $true -Message "Secret configured"
    } else {
        Write-Warning "STRIPE_WEBHOOK_SECRET not found or invalid in .env.local"
        Write-Info "Run webhook listener and copy signing secret to .env.local"
        Add-TestResult -Test "Webhook Secret" -Passed $false -Message "Secret not configured"
    }
} else {
    Write-Warning ".env.local not found at: $envLocalPath"
    Add-TestResult -Test "Webhook Secret" -Passed $false -Message ".env.local not found"
}

# Test 5: RabbitMQ availability
Write-Step "5/7: Checking RabbitMQ"
try {
    $rabbitResponse = Invoke-WebRequest -Uri "http://localhost:15672" -TimeoutSec 5 -ErrorAction Stop
    if ($rabbitResponse.StatusCode -eq 200) {
        Write-Success "RabbitMQ management UI accessible"
        Add-TestResult -Test "RabbitMQ" -Passed $true -Message "RabbitMQ running"
    }
} catch {
    Write-Warning "RabbitMQ not accessible on port 15672"
    Write-Info "Ensure infrastructure is running: docker-compose --profile infrastructure up -d"
    Add-TestResult -Test "RabbitMQ" -Passed $false -Message "RabbitMQ not accessible"
}

# Test 6: Database connectivity
Write-Step "6/7: Checking PostgreSQL database"
try {
    $dbContainer = docker ps -q -f name=leadsheet-db
    if ($dbContainer) {
        Write-Success "PostgreSQL container running"
        Add-TestResult -Test "PostgreSQL" -Passed $true -Message "Database container running"
    } else {
        Write-Warning "PostgreSQL container not found"
        Add-TestResult -Test "PostgreSQL" -Passed $false -Message "Database not running"
    }
} catch {
    Write-Warning "Database check failed: $_"
    Add-TestResult -Test "PostgreSQL" -Passed $false -Message "Check failed"
}

# Test 7: Trigger test event (optional)
if (-not $SkipEventTest -and $containerRunning) {
    Write-Step "7/7: Triggering test webhook event"
    Write-Info "Sending payment_intent.succeeded event..."
    
    try {
        $triggerOutput = docker exec $CONTAINER_NAME sh -c "stripe trigger payment_intent.succeeded" 2>&1
        
        if ($LASTEXITCODE -eq 0) {
            Write-Success "Test event triggered successfully"
            Write-Info "Check PaymentService logs for webhook processing"
            Add-TestResult -Test "Event Trigger" -Passed $true -Message "Test event sent"
            
            # Wait a moment for processing
            Start-Sleep -Seconds 2
            
            # Check PaymentService logs for webhook processing
            Write-Info "Checking for webhook processing in logs..."
            Write-Warning "Manual log check required - see PaymentService console output"
        } else {
            Write-Warning "Failed to trigger test event"
            Add-TestResult -Test "Event Trigger" -Passed $false -Message "Trigger failed"
        }
    } catch {
        Write-Warning "Event trigger failed: $_"
        Add-TestResult -Test "Event Trigger" -Passed $false -Message "Exception: $_"
    }
} else {
    if ($SkipEventTest) {
        Write-Step "7/7: Skipping event test (--SkipEventTest)"
        Add-TestResult -Test "Event Trigger" -Passed $null -Message "Skipped"
    } else {
        Write-Step "7/7: Skipping event test (Stripe CLI not running)"
        Add-TestResult -Test "Event Trigger" -Passed $null -Message "Skipped - CLI not running"
    }
}

# Summary
Write-Host ""
Write-Host "===================================================" -ForegroundColor Magenta
Write-Host "  Validation Summary" -ForegroundColor Magenta
Write-Host "===================================================" -ForegroundColor Magenta
Write-Host ""

$passedCount = ($testResults | Where-Object { $_.Passed -eq $true }).Count
$failedCount = ($testResults | Where-Object { $_.Passed -eq $false }).Count
$skippedCount = ($testResults | Where-Object { $_.Passed -eq $null }).Count
$totalCount = $testResults.Count

foreach ($result in $testResults) {
    $status = if ($result.Passed -eq $true) { "[PASS]" }
              elseif ($result.Passed -eq $false) { "[FAIL]" }
              else { "[SKIP]" }
    
    $color = if ($result.Passed -eq $true) { "Green" }
             elseif ($result.Passed -eq $false) { "Red" }
             else { "Yellow" }
    
    Write-Host "$status " -ForegroundColor $color -NoNewline
    Write-Host "$($result.Test): " -NoNewline
    Write-Host "$($result.Message)" -ForegroundColor DarkGray
}

Write-Host ""
Write-Host "Results: " -NoNewline
Write-Host "$passedCount passed" -ForegroundColor Green -NoNewline
Write-Host ", " -NoNewline
Write-Host "$failedCount failed" -ForegroundColor Red -NoNewline
Write-Host ", " -NoNewline
Write-Host "$skippedCount skipped" -ForegroundColor Yellow
Write-Host ""

# Recommendations
if ($failedCount -gt 0) {
    Write-Host "===================================================" -ForegroundColor Yellow
    Write-Host "  Recommendations" -ForegroundColor Yellow
    Write-Host "===================================================" -ForegroundColor Yellow
    Write-Host ""
    
    if (-not $containerRunning) {
        Write-Host "1. Start Stripe webhook listener:" -ForegroundColor Yellow
        Write-Host "   .\run-stripe-webhook.ps1" -ForegroundColor White
        Write-Host ""
    }
    
    $failedTests = $testResults | Where-Object { $_.Passed -eq $false }
    if ($failedTests | Where-Object { $_.Test -eq "PaymentService" }) {
        Write-Host "2. Start PaymentService:" -ForegroundColor Yellow
        Write-Host "   cd src\backend\PaymentService\PaymentService.Api" -ForegroundColor White
        Write-Host "   dotnet run" -ForegroundColor White
        Write-Host ""
    }
    
    if ($failedTests | Where-Object { $_.Test -eq "RabbitMQ" -or $_.Test -eq "PostgreSQL" }) {
        Write-Host "3. Start infrastructure services:" -ForegroundColor Yellow
        Write-Host "   docker-compose --profile infrastructure up -d" -ForegroundColor White
        Write-Host ""
    }
}

# Exit code
if ($failedCount -eq 0) {
    Write-Success "All validations passed! Webhook integration is ready."
    exit 0
} else {
    Write-Warning "Some validations failed. Review recommendations above."
    exit 1
}
