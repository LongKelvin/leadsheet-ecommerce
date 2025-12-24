#!/usr/bin/env pwsh
#Requires -Version 7.0

<#
.SYNOPSIS
    Triggers Stripe webhook test events for local development.

.DESCRIPTION
    Uses Stripe CLI (running in Docker) to trigger webhook events that simulate
    real Stripe events. Useful for testing PaymentService webhook handlers without
    requiring actual payments.

.PARAMETER Event
    Stripe event type to trigger. Common values:
    - payment_intent.succeeded
    - payment_intent.payment_failed
    - charge.refunded
    - payment_intent.canceled

.PARAMETER PaymentIntentId
    Optional PaymentIntent ID to use. If not provided, Stripe generates one.

.PARAMETER Amount
    Payment amount in cents. Default: 5000 ($50.00)

.PARAMETER Currency
    Payment currency code. Default: usd

.EXAMPLE
    .\trigger-webhook-event.ps1 -Event payment_intent.succeeded
    # Trigger successful payment webhook

.EXAMPLE
    .\trigger-webhook-event.ps1 -Event payment_intent.payment_failed -Amount 10000
    # Trigger failed payment of $100

.EXAMPLE
    .\trigger-webhook-event.ps1 -Event charge.refunded -PaymentIntentId pi_abc123
    # Trigger refund for specific payment
#>

param(
    [Parameter(Mandatory=$true)]
    [ValidateSet(
        'payment_intent.succeeded',
        'payment_intent.payment_failed',
        'payment_intent.canceled',
        'charge.refunded',
        'charge.succeeded',
        'charge.failed'
    )]
    [string]$Event,
    
    [Parameter(Mandatory=$false)]
    [string]$PaymentIntentId,
    
    [Parameter(Mandatory=$false)]
    [int]$Amount = 5000,
    
    [Parameter(Mandatory=$false)]
    [string]$Currency = "usd"
)

$ErrorActionPreference = "Stop"

# Constants
$CONTAINER_NAME = "leadsheet-stripe-cli"

# Colors
function Write-Success { Write-Host "✓ $args" -ForegroundColor Green }
function Write-Info { Write-Host "→ $args" -ForegroundColor Cyan }
function Write-Warning { Write-Host "⚠ $args" -ForegroundColor Yellow }
function Write-Error { Write-Host "✗ $args" -ForegroundColor Red }

Write-Host ""
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Magenta
Write-Host "  Stripe Webhook Event Trigger" -ForegroundColor Magenta
Write-Host "═══════════════════════════════════════════════════════" -ForegroundColor Magenta
Write-Host ""

# Check if container is running
Write-Info "Checking Stripe CLI container..."
$containerStatus = docker ps -q -f name=$CONTAINER_NAME
if (-not $containerStatus) {
    Write-Error "Stripe CLI container not running."
    Write-Info "Start webhook listener first:"
    Write-Host "  .\run-stripe-webhook.ps1" -ForegroundColor Yellow
    exit 1
}
Write-Success "Container running: $CONTAINER_NAME"

# Build trigger command
Write-Info "Triggering event: $Event"
$triggerCmd = "stripe trigger $Event"

# Add overrides if specified
if ($PaymentIntentId) {
    $triggerCmd += " --override payment_intent:id=$PaymentIntentId"
    Write-Info "Using PaymentIntent: $PaymentIntentId"
}

$triggerCmd += " --override payment_intent:amount=$Amount"
$triggerCmd += " --override payment_intent:currency=$Currency"

Write-Info "Amount: $($Amount / 100) $($Currency.ToUpper())"
Write-Host ""

# Execute trigger
Write-Host "───────────────────────────────────────────────────────" -ForegroundColor DarkGray
try {
    $output = docker exec $CONTAINER_NAME sh -c $triggerCmd 2>&1
    
    Write-Host $output
    Write-Host "───────────────────────────────────────────────────────" -ForegroundColor DarkGray
    Write-Host ""
    
    Write-Success "Event triggered successfully"
    Write-Info "Check PaymentService logs for webhook processing"
    Write-Info "Check OrderService logs for event consumer reaction"
    
} catch {
    Write-Host "───────────────────────────────────────────────────────" -ForegroundColor DarkGray
    Write-Host ""
    Write-Error "Failed to trigger event"
    Write-Info "Error: $_"
    exit 1
}

Write-Host ""
Write-Info "View real-time webhook logs:"
Write-Host "  docker logs -f $CONTAINER_NAME" -ForegroundColor Yellow
