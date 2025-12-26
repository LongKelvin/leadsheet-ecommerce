#!/usr/bin/env bash

set -euo pipefail

# Stripe Webhook Local Testing (Docker/WSL)
# This script runs Stripe CLI in Docker to forward webhook events
# from Stripe Cloud to PaymentService running in Docker.
# Designed to run from WSL or Docker environments.

# Configuration
CONTAINER_NAME="leadsheet-stripe-cli"
VOLUME_NAME="stripe-cli-config"
IMAGE_NAME="stripe/stripe-cli:latest"
NETWORK_NAME="${NETWORK_NAME:-leadsheetnetwork}"

# Auto-detect endpoint based on environment
# When running in Docker/WSL, use the service name instead of localhost
if [ -n "${DOTNET_RUNNING_IN_CONTAINER:-}" ] || grep -q WSL /proc/version 2>/dev/null; then
    DEFAULT_ENDPOINT="http://payment-service:8080/api/webhooks/stripe"
else
    DEFAULT_ENDPOINT="https://localhost:5141/api/webhooks/stripe"
fi

WEBHOOK_ENDPOINT="${WEBHOOK_ENDPOINT:-$DEFAULT_ENDPOINT}"
DEVICE_NAME="${DEVICE_NAME:-leadsheet-dev}"

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
MAGENTA='\033[0;35m'
GRAY='\033[0;90m'
NC='\033[0m' # No Color

# Helper functions
print_success() { echo -e "${GREEN}✓ $1${NC}"; }
print_info() { echo -e "${CYAN}→ $1${NC}"; }
print_warning() { echo -e "${YELLOW}⚠ $1${NC}"; }
print_error() { echo -e "${RED}✗ $1${NC}"; }
print_header() { echo -e "${MAGENTA}$1${NC}"; }

# Banner
echo ""
print_header "═══════════════════════════════════════════════════════"
print_header "  Stripe Webhook Local Testing (Docker/WSL)"
print_header "═══════════════════════════════════════════════════════"
echo ""

# Detect environment
print_info "Detecting environment..."
if grep -q WSL /proc/version 2>/dev/null; then
    print_success "Environment: WSL"
    ENV_TYPE="WSL"
elif [ -n "${DOTNET_RUNNING_IN_CONTAINER:-}" ]; then
    print_success "Environment: Docker Container"
    ENV_TYPE="CONTAINER"
else
    print_success "Environment: Native Linux/Unix"
    ENV_TYPE="NATIVE"
fi
echo ""

# Check Docker
print_info "Checking Docker..."
if ! command -v docker &> /dev/null; then
    print_error "Docker not found. Install Docker: https://www.docker.com/products/docker-desktop"
    exit 1
fi

if ! docker info &> /dev/null; then
    print_error "Docker daemon not running. Start Docker and try again."
    exit 1
fi

print_success "Docker detected: $(docker --version)"

# Parse arguments
STOP_EXISTING=false
while [[ $# -gt 0 ]]; do
    case $1 in
        --stop-existing)
            STOP_EXISTING=true
            shift
            ;;
        --endpoint)
            WEBHOOK_ENDPOINT="$2"
            shift 2
            ;;
        --help)
            echo "Usage: $0 [OPTIONS]"
            echo ""
            echo "Options:"
            echo "  --stop-existing    Stop and remove existing container"
            echo "  --endpoint URL     Custom webhook endpoint (default: https://localhost:5141/api/webhooks/stripe)"
            echo "  --help             Show this help message"
            echo ""
            echo "Environment Variables:"
            echo "  WEBHOOK_ENDPOINT   PaymentService webhook URL"
            echo "  DEVICE_NAME        Device name for Stripe login (default: leadsheet-dev)"
            exit 0
            ;;
        *)
            print_error "Unknown option: $1"
            echo "Run '$0 --help' for usage"
            exit 1
            ;;
    esac
done

# Stop existing container if requested
if [ "$STOP_EXISTING" = true ]; then
    print_info "Stopping existing container..."
    docker stop "$CONTAINER_NAME" 2>/dev/null || true
    docker rm "$CONTAINER_NAME" 2>/dev/null || true
    print_success "Cleanup complete"
fi

# Check if container already running
if docker ps -q -f name="$CONTAINER_NAME" | grep -q .; then
    print_warning "Container '$CONTAINER_NAME' already running."
    print_info "To view logs: docker logs -f $CONTAINER_NAME"
    print_info "To stop: docker stop $CONTAINER_NAME"
    print_info "To restart: $0 --stop-existing"
    exit 0
fi

# Pull Stripe CLI image
print_info "Pulling Stripe CLI Docker image (first run only)..."
docker pull "$IMAGE_NAME" > /dev/null 2>&1
print_success "Stripe CLI image ready"

# Check if Docker network exists
print_info "Checking Docker network '$NETWORK_NAME'..."
if ! docker network inspect "$NETWORK_NAME" &> /dev/null; then
    print_warning "Network '$NETWORK_NAME' not found"
    print_info "Creating network '$NETWORK_NAME'..."
    docker network create "$NETWORK_NAME" > /dev/null 2>&1
    print_success "Network created"
else
    print_success "Network exists"
fi

# Create persistent volume
print_info "Creating persistent volume for authentication..."
docker volume create "$VOLUME_NAME" > /dev/null 2>&1
print_success "Volume '$VOLUME_NAME' ready"

# Check authentication
print_info "Checking authentication status..."
IS_AUTHENTICATED=false
if docker run --rm -v "$VOLUME_NAME:/root/.config/stripe" "$IMAGE_NAME" config --list 2>&1 | grep -q "account_id"; then
    IS_AUTHENTICATED=true
    print_success "Already authenticated with Stripe"
fi

# Start container
print_info "Starting Stripe CLI container..."
print_info "Forwarding: Stripe Cloud → $WEBHOOK_ENDPOINT"
echo ""

# First-run authentication
if [ "$IS_AUTHENTICATED" = false ]; then
    print_header "═══════════════════════════════════════════════════════"
    print_header "  FIRST RUN: Authentication Required"
    print_header "═══════════════════════════════════════════════════════"
    echo ""
    echo -e "${YELLOW}Stripe CLI will open your browser for authentication.${NC}"
    echo ""
    echo -e "${YELLOW}Steps:${NC}"
    echo -e "${YELLOW}  1. Browser opens to Stripe login page${NC}"
    echo -e "${YELLOW}  2. Login with your Stripe account${NC}"
    echo -e "${YELLOW}  3. Allow access when prompted${NC}"
    echo -e "${YELLOW}  4. Return here - webhook listener will start${NC}"
    echo ""
    
    if [ "$ENV_TYPE" = "WSL" ]; then
        echo -e "${CYAN}WSL Note: Browser will open in Windows${NC}"
        echo ""
    fi
    
    read -p "Press Enter to continue..."
    
    # Interactive login
    print_info "Authenticating with Stripe..."
    docker run --rm -it \
        -v "$VOLUME_NAME:/root/.config/stripe" \
        "$IMAGE_NAME" login --device-name "$DEVICE_NAME"
    
    if [ $? -ne 0 ]; then
        print_error "Authentication failed. Check your internet connection and try again."
        exit 1
    fi
    
    print_success "Authentication complete"
    echo ""
fi

# Run webhook listener
print_header "═══════════════════════════════════════════════════════"
print_header "  Webhook Listener Starting"
print_header "═══════════════════════════════════════════════════════"
echo ""

# Determine if we need --skip-verify based on endpoint
if [[ "$WEBHOOK_ENDPOINT" == http://* ]]; then
    print_info "Using HTTP endpoint (--skip-verify enabled)"
    CONTAINER_ID=$(docker run -d --name "$CONTAINER_NAME" \
        --network "$NETWORK_NAME" \
        -v "$VOLUME_NAME:/root/.config/stripe" \
        "$IMAGE_NAME" \
        listen --forward-to "$WEBHOOK_ENDPOINT" --skip-verify)
else
    CONTAINER_ID=$(docker run -d --name "$CONTAINER_NAME" \
        --network "$NETWORK_NAME" \
        -v "$VOLUME_NAME:/root/.config/stripe" \
        "$IMAGE_NAME" \
        listen --forward-to "$WEBHOOK_ENDPOINT")
fi

if [ $? -ne 0 ]; then
    print_error "Failed to start Stripe CLI container"
    exit 1
fi

print_success "Container started: $CONTAINER_NAME"
print_success "Connected to network: $NETWORK_NAME"
echo ""

# Wait for container to initialize
print_info "Waiting for container to initialize..."
sleep 2

# Verify container is still running
if ! docker ps -q -f name="$CONTAINER_NAME" | grep -q .; then
    print_error "Container exited unexpectedly!"
    print_info "Checking logs for errors..."
    docker logs "$CONTAINER_NAME"
    print_error "Container failed to start. Check the logs above."
    exit 1
fi

print_success "Container is running"
echo ""

# Wait for signing secret
print_info "Waiting for webhook signing secret..."
sleep 3

# Extract signing secret
LOGS=$(docker logs "$CONTAINER_NAME" 2>&1)
SIGNING_SECRET=$(echo "$LOGS" | grep -o 'whsec_[a-zA-Z0-9]*' | head -n 1)

if [ -n "$SIGNING_SECRET" ]; then
    echo ""
    print_header "═══════════════════════════════════════════════════════"
    print_header "  WEBHOOK SIGNING SECRET"
    print_header "═══════════════════════════════════════════════════════"
    echo ""
    echo -e "${YELLOW}Add this to your configuration:${NC}"
    echo ""
    
    if [ "$ENV_TYPE" = "WSL" ] || [ "$ENV_TYPE" = "CONTAINER" ]; then
        echo -e "${GRAY}For Docker Compose (.env file):${NC}"
        echo -e "${GREEN}STRIPE_WEBHOOK_SECRET=$SIGNING_SECRET${NC}"
        echo ""
        echo -e "${GRAY}Or add to PaymentService environment in docker-compose.services.yml:${NC}"
        echo -e "${GREEN}  - STRIPE_WEBHOOK_SECRET=$SIGNING_SECRET${NC}"
    else
        echo -e "${GRAY}For local development (.env.local file):${NC}"
        echo -e "${GREEN}STRIPE_WEBHOOK_SECRET=$SIGNING_SECRET${NC}"
    fi
    
    echo ""
    echo -e "${YELLOW}Then restart PaymentService to load the new secret.${NC}"
    echo ""
    print_header "═══════════════════════════════════════════════════════"
    echo ""
else
    print_warning "Could not extract signing secret from logs"
    print_info "Check container logs: docker logs $CONTAINER_NAME"
fi

# Show status
print_success "Webhook listener active"
print_info "Environment: $ENV_TYPE"
print_info "Endpoint: $WEBHOOK_ENDPOINT"
print_info "Container: $CONTAINER_NAME"
print_info "Network: $NETWORK_NAME"
echo ""
echo -e "${CYAN}Quick Commands:${NC}"
echo -e "  ${GRAY}View logs:${NC}   docker logs -f $CONTAINER_NAME"
echo -e "  ${GRAY}Stop:${NC}        docker stop $CONTAINER_NAME"
echo -e "  ${GRAY}Remove:${NC}      docker rm $CONTAINER_NAME"
echo ""
echo -e "${YELLOW}Press Ctrl+C to stop streaming logs (container keeps running)${NC}"
echo ""
echo -e "${GRAY}───────────────────────────────────────────────────────${NC}"
echo -e "${GRAY}Container logs (live):${NC}"
echo -e "${GRAY}───────────────────────────────────────────────────────${NC}"
echo ""

# Stream logs (handle Ctrl+C gracefully)
trap 'echo ""; print_info "Log streaming stopped"; echo ""; print_info "Container still running. To stop: docker stop $CONTAINER_NAME"; exit 0' INT

docker logs -f "$CONTAINER_NAME"
