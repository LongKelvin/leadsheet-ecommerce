#!/usr/bin/env pwsh

<#
.SYNOPSIS
    Starts Stripe CLI via Docker for local webhook testing.

.DESCRIPTION
    This script runs Stripe CLI in a Docker container to forward webhook events
    from Stripe Cloud to local PaymentService. No manual installation required.

    The script:
    - Pulls Stripe CLI Docker image (first run only)
    - Creates persistent config volume (authentication survives restarts)
    - Starts webhook listener forwarding to PaymentService
    - Displays webhook signing secret for .env.local
    - Streams logs to console

.PARAMETER WebhookEndpoint
    PaymentService webhook endpoint URL. Default: https://localhost:5141/api/webhooks/stripe

.PARAMETER DeviceName
    Device name for Stripe CLI login. Default: leadsheet-dev

.PARAMETER StopExisting
    Stop and remove existing container before starting new one.

.EXAMPLE
    .\run-stripe-webhook.ps1
    # Uses default endpoint https://localhost:5141/api/webhooks/stripe

.EXAMPLE
    .\run-stripe-webhook.ps1 -WebhookEndpoint https://localhost:5000/api/webhooks/stripe
    # Custom endpoint for different port

.EXAMPLE
    .\run-stripe-webhook.ps1 -StopExisting
    # Cleanup existing container before starting
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$WebhookEndpoint = "http://host.docker.internal:5141/api/payments/webhooks/stripe",
    
    [Parameter(Mandatory=$false)]
    [string]$DeviceName = "leadsheet-dev",
    
    [Parameter(Mandatory=$false)]
    [switch]$StopExisting
)

$ErrorActionPreference = "Stop"

# Constants
$CONTAINER_NAME = "leadsheet-stripe-cli"
$VOLUME_NAME = "stripe-cli-config"
$IMAGE_NAME = "stripe/stripe-cli:latest"

# Colors
function Write-Success { Write-Host "[OK] $args" -ForegroundColor Green }
function Write-Info { Write-Host "[INFO] $args" -ForegroundColor Cyan }
function Write-Warning { Write-Host "[WARN] $args" -ForegroundColor Yellow }
function Write-Error { Write-Host "[ERROR] $args" -ForegroundColor Red }

# Banner
Write-Host ""
Write-Host "===================================================" -ForegroundColor Magenta
Write-Host "  Stripe Webhook Local Testing (Docker)" -ForegroundColor Magenta
Write-Host "===================================================" -ForegroundColor Magenta
Write-Host ""

# Check Docker
Write-Info "Checking Docker..."
try {
    $dockerVersion = docker --version 2>&1
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Docker not found. Install Docker Desktop: https://www.docker.com/products/docker-desktop"
        exit 1
    }
    Write-Success "Docker detected: $dockerVersion"
} catch {
    Write-Error "Docker not running. Start Docker Desktop and try again."
    exit 1
}

# Stop existing container if requested
if ($StopExisting) {
    Write-Info "Stopping existing container..."
    docker stop $CONTAINER_NAME 2>&1 | Out-Null
    docker rm $CONTAINER_NAME 2>&1 | Out-Null
    Write-Success "Cleanup complete"
}

# Check if container already running
$existingContainer = docker ps -q -f name=$CONTAINER_NAME
if ($existingContainer) {
    Write-Warning "Container '$CONTAINER_NAME' already running."
    Write-Info "To view logs: docker logs -f $CONTAINER_NAME"
    Write-Info "To stop: docker stop $CONTAINER_NAME"
    Write-Info "To restart with cleanup: .\run-stripe-webhook.ps1 -StopExisting"
    exit 0
}

# Pull Stripe CLI image
Write-Info "Pulling Stripe CLI Docker image (first run only)..."
docker pull $IMAGE_NAME | Out-Null
Write-Success "Stripe CLI image ready"

# Create persistent volume for config
Write-Info "Creating persistent volume for authentication..."
docker volume create $VOLUME_NAME 2>&1 | Out-Null
Write-Success "Volume '$VOLUME_NAME' ready"

# Check if already authenticated
$isAuthenticated = $false
$testAuth = docker run --rm -v "${VOLUME_NAME}:/root/.config/stripe" $IMAGE_NAME config --list 2>&1
if ($testAuth -match "live_mode") {
    $isAuthenticated = $true
    Write-Success "Already authenticated with Stripe"
}

# Start container
Write-Info "Starting Stripe CLI container..."
Write-Info "Forwarding: Stripe Cloud → $WebhookEndpoint"
Write-Host ""

# Authentication instructions
if (-not $isAuthenticated) {
    Write-Host "===================================================" -ForegroundColor Yellow
    Write-Host "  FIRST RUN: Authentication Required" -ForegroundColor Yellow
    Write-Host "===================================================" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Starting Stripe authentication..." -ForegroundColor Yellow
    Write-Host "The browser will open automatically with the authentication URL." -ForegroundColor Yellow
    Write-Host ""
    
    # Generate authentication link
    Write-Info "Generating authentication link..."
    $loginCmd = "docker run --rm -v `"${VOLUME_NAME}:/root/.config/stripe`" $IMAGE_NAME login --device-name $DeviceName --print-secret"
    $loginOutput = Invoke-Expression $loginCmd 2>&1 | Out-String
    
    # Extract authentication URL
    $authUrl = ""
    if ($loginOutput -match "(https://dashboard\.stripe\.com/stripecli/confirm_auth\?t=[a-zA-Z0-9]+)") {
        $authUrl = $matches[1]
    }
    
    if ($authUrl) {
        Write-Host ""
        Write-Host "===================================================" -ForegroundColor Cyan
        Write-Host "  Authentication URL Generated" -ForegroundColor Cyan
        Write-Host "===================================================" -ForegroundColor Cyan
        Write-Host ""
        Write-Host $authUrl -ForegroundColor White -BackgroundColor DarkBlue
        Write-Host ""
        
        # Try to open browser automatically
        try {
            Start-Process $authUrl
            Write-Success "Browser opened automatically"
            Write-Host ""
        } catch {
            Write-Warning "Could not open browser automatically"
            Write-Host "Please manually copy and open the URL above" -ForegroundColor Yellow
            Write-Host ""
        }
        
        Write-Host "Steps:" -ForegroundColor Yellow
        Write-Host "  1. Login with your Stripe account in the browser" -ForegroundColor Yellow
        Write-Host "  2. Click 'Allow access' when prompted" -ForegroundColor Yellow
        Write-Host "  3. Return here - setup will continue automatically" -ForegroundColor Yellow
        Write-Host ""
        Write-Host "Waiting for authentication (timeout: 5 minutes)..." -ForegroundColor Yellow
        
        # Wait for authentication to complete
        $maxWait = 300  # 5 minutes
        $elapsed = 0
        $dots = ""
        while ($elapsed -lt $maxWait) {
            Write-Host -NoNewline "`rChecking authentication$dots   "
            Start-Sleep -Seconds 3
            $elapsed += 3
            $dots += "."
            if ($dots.Length -gt 3) { $dots = "" }
            
            # Check if authenticated
            $checkAuth = docker run --rm -v "${VOLUME_NAME}:/root/.config/stripe" $IMAGE_NAME config --list 2>&1
            if ($checkAuth -match "live_mode") {
                Write-Host ""
                Write-Host ""
                Write-Success "Authentication successful!"
                break
            }
        }
        
        if ($elapsed -ge $maxWait) {
            Write-Host ""
            Write-Error "Authentication timed out after 5 minutes"
            Write-Info "Please try running the script again"
            exit 1
        }
    } else {
        Write-Warning "Could not extract authentication URL"
        Write-Info "Falling back to interactive authentication..."
        docker run --rm -it -v "${VOLUME_NAME}:/root/.config/stripe" $IMAGE_NAME login --device-name $DeviceName
    }
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Authentication failed. Check your internet connection and try again."
        exit 1
    }
    
    Write-Success "Authentication complete"
    Write-Host ""
}

# Run webhook listener
Write-Host "===================================================" -ForegroundColor Green
Write-Host "  Webhook Listener Starting" -ForegroundColor Green
Write-Host "===================================================" -ForegroundColor Green
Write-Host ""

# Start container in background with proper configuration
Write-Info "Starting Stripe webhook listener..."
$containerId = docker run -d --name $CONTAINER_NAME `
    --add-host host.docker.internal:host-gateway `
    --restart unless-stopped `
    -v "${VOLUME_NAME}:/root/.config/stripe" `
    $IMAGE_NAME `
    listen --forward-to $WebhookEndpoint --print-secret --skip-verify 2>&1

if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to start Stripe CLI container"
    Write-Info "Check if container already exists: docker ps -a | Select-String leadsheet-stripe"
    exit 1
}

Write-Success "Container started: $CONTAINER_NAME"
Write-Host ""

# Wait for container to initialize and signing secret to be generated
Write-Info "Waiting for webhook signing secret..."
$maxWait = 30
$elapsed = 0
$signingSecret = ""

while ($elapsed -lt $maxWait -and [string]::IsNullOrEmpty($signingSecret)) {
    Start-Sleep -Seconds 2
    $elapsed += 2
    
    # Check if container is still running
    $containerStatus = docker inspect --format='{{.State.Running}}' $CONTAINER_NAME 2>&1
    if ($containerStatus -ne "true") {
        Write-Error "Container stopped unexpectedly"
        Write-Info "Container logs:"
        docker logs $CONTAINER_NAME
        Write-Info "Cleaning up..."
        docker rm $CONTAINER_NAME 2>&1 | Out-Null
        exit 1
    }
    
    # Try to extract signing secret from logs
    $logs = docker logs $CONTAINER_NAME 2>&1
    foreach ($line in $logs) {
        if ($line -match "(whsec_[a-zA-Z0-9]+)") {
            $signingSecret = $matches[1]
            break
        }
    }
    
    if (-not [string]::IsNullOrEmpty($signingSecret)) {
        break
    }
    
    Write-Host -NoNewline "`rWaiting for signing secret... $elapsed seconds"
}

Write-Host ""  # New line after waiting

if ([string]::IsNullOrEmpty($signingSecret)) {
    Write-Warning "Could not extract signing secret within $maxWait seconds"
    Write-Info "Container logs:"
    docker logs $CONTAINER_NAME
    Write-Info "Container may still be initializing. Check logs with: docker logs -f $CONTAINER_NAME"
} else {
    Write-Host ""
    Write-Host "===================================================" -ForegroundColor Cyan
    Write-Host "  WEBHOOK SIGNING SECRET" -ForegroundColor Cyan
    Write-Host "===================================================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Add this to your .env.local file:" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "STRIPE_WEBHOOK_SECRET=$signingSecret" -ForegroundColor White -BackgroundColor DarkGray
    Write-Host ""
    Write-Host "Then restart PaymentService to load the new secret." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "===================================================" -ForegroundColor Cyan
    Write-Host ""
}

# Verify container is running
$containerRunning = docker inspect --format='{{.State.Running}}' $CONTAINER_NAME 2>&1
if ($containerRunning -ne "true") {
    Write-Error "Container is not running. Cannot attach to logs."
    Write-Info "Container logs:"
    docker logs $CONTAINER_NAME
    Write-Info "Cleaning up..."
    docker rm $CONTAINER_NAME 2>&1 | Out-Null
    exit 1
}

# Show status
Write-Success "Webhook listener active"
Write-Info "Endpoint: $WebhookEndpoint"
Write-Info "Container: $CONTAINER_NAME"
Write-Host ""
Write-Host "Press Ctrl+C to stop the listener" -ForegroundColor Yellow
Write-Host ""
Write-Host "---------------------------------------------------" -ForegroundColor DarkGray
Write-Host "Streaming container logs (Ctrl+C to exit):" -ForegroundColor DarkGray
Write-Host "---------------------------------------------------" -ForegroundColor DarkGray
Write-Host ""

# Stream logs - this will block until Ctrl+C
try {
    # Attach to container output
    docker logs -f $CONTAINER_NAME
} catch {
    # Handle Ctrl+C gracefully
    Write-Host ""
    Write-Info "Log streaming stopped"
}

Write-Host ""
Write-Host "===================================================" -ForegroundColor Yellow
Write-Host "  Container is still running in background" -ForegroundColor Yellow
Write-Host "===================================================" -ForegroundColor Yellow
Write-Host ""
Write-Info "To view logs again: docker logs -f $CONTAINER_NAME"
Write-Info "To stop listener: docker stop $CONTAINER_NAME"
Write-Info "To remove container: docker rm $CONTAINER_NAME"
Write-Info "To restart this script: .\run-stripe-webhook.ps1 -StopExisting"
Write-Host ""
