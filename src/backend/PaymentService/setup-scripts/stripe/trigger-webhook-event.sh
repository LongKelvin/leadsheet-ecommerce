#!/usr/bin/env bash

set -euo pipefail

# Stripe Webhook Event Trigger
# Uses Stripe CLI in Docker to trigger test webhook events

# Constants
CONTAINER_NAME="leadsheet-stripe-cli"
EVENT=""
PAYMENT_INTENT_ID=""
AMOUNT=5000
CURRENCY="usd"

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
MAGENTA='\033[0;35m'
GRAY='\033[0;90m'
NC='\033[0m'

print_success() { echo -e "${GREEN}✓ $1${NC}"; }
print_info() { echo -e "${CYAN}→ $1${NC}"; }
print_warning() { echo -e "${YELLOW}⚠ $1${NC}"; }
print_error() { echo -e "${RED}✗ $1${NC}"; }
print_header() { echo -e "${MAGENTA}$1${NC}"; }

# Parse arguments
show_help() {
    echo "Usage: $0 --event EVENT_TYPE [OPTIONS]"
    echo ""
    echo "Trigger Stripe webhook test events for local development."
    echo ""
    echo "Required:"
    echo "  --event TYPE          Event type to trigger"
    echo ""
    echo "Optional:"
    echo "  --payment-intent-id ID    Specific PaymentIntent ID"
    echo "  --amount CENTS           Amount in cents (default: 5000)"
    echo "  --currency CODE          Currency code (default: usd)"
    echo "  --help                   Show this help"
    echo ""
    echo "Supported Events:"
    echo "  payment_intent.succeeded"
    echo "  payment_intent.payment_failed"
    echo "  payment_intent.canceled"
    echo "  charge.refunded"
    echo "  charge.succeeded"
    echo "  charge.failed"
    echo ""
    echo "Examples:"
    echo "  $0 --event payment_intent.succeeded"
    echo "  $0 --event payment_intent.payment_failed --amount 10000"
    echo "  $0 --event charge.refunded --payment-intent-id pi_abc123"
    exit 0
}

while [[ $# -gt 0 ]]; do
    case $1 in
        --event)
            EVENT="$2"
            shift 2
            ;;
        --payment-intent-id)
            PAYMENT_INTENT_ID="$2"
            shift 2
            ;;
        --amount)
            AMOUNT="$2"
            shift 2
            ;;
        --currency)
            CURRENCY="$2"
            shift 2
            ;;
        --help)
            show_help
            ;;
        *)
            print_error "Unknown option: $1"
            echo "Run '$0 --help' for usage"
            exit 1
            ;;
    esac
done

# Validate required parameters
if [ -z "$EVENT" ]; then
    print_error "Event type is required"
    echo "Run '$0 --help' for usage"
    exit 1
fi

# Banner
echo ""
print_header "═══════════════════════════════════════════════════════"
print_header "  Stripe Webhook Event Trigger"
print_header "═══════════════════════════════════════════════════════"
echo ""

# Check container
print_info "Checking Stripe CLI container..."
if ! docker ps -q -f name="$CONTAINER_NAME" | grep -q .; then
    print_error "Stripe CLI container not running."
    print_info "Start webhook listener first:"
    echo -e "${YELLOW}  ./run-stripe-webhook.sh${NC}"
    exit 1
fi
print_success "Container running: $CONTAINER_NAME"

# Build trigger command
print_info "Triggering event: $EVENT"
TRIGGER_CMD="stripe trigger $EVENT"

if [ -n "$PAYMENT_INTENT_ID" ]; then
    TRIGGER_CMD="$TRIGGER_CMD --override payment_intent:id=$PAYMENT_INTENT_ID"
    print_info "Using PaymentIntent: $PAYMENT_INTENT_ID"
fi

TRIGGER_CMD="$TRIGGER_CMD --override payment_intent:amount=$AMOUNT"
TRIGGER_CMD="$TRIGGER_CMD --override payment_intent:currency=$CURRENCY"

AMOUNT_DISPLAY=$(echo "scale=2; $AMOUNT / 100" | bc)
print_info "Amount: \$$AMOUNT_DISPLAY ${CURRENCY^^}"
echo ""

# Execute trigger
echo -e "${GRAY}───────────────────────────────────────────────────────${NC}"
if docker exec "$CONTAINER_NAME" sh -c "$TRIGGER_CMD"; then
    echo -e "${GRAY}───────────────────────────────────────────────────────${NC}"
    echo ""
    print_success "Event triggered successfully"
    print_info "Check PaymentService logs for webhook processing"
    print_info "Check OrderService logs for event consumer reaction"
else
    echo -e "${GRAY}───────────────────────────────────────────────────────${NC}"
    echo ""
    print_error "Failed to trigger event"
    exit 1
fi

echo ""
print_info "View real-time webhook logs:"
echo -e "${YELLOW}  docker logs -f $CONTAINER_NAME${NC}"
