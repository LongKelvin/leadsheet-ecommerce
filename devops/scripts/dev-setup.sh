#!/bin/bash

# LeadSheetEcommerce Development Environment Setup
# This script helps start infrastructure and selected services for development

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

echo -e "${BLUE}🚀 LeadSheetEcommerce Development Environment Setup${NC}"
echo ""

# Function to print colored messages
print_info() {
    echo -e "${BLUE}ℹ️  $1${NC}"
}

print_success() {
    echo -e "${GREEN}✅ $1${NC}"
}

print_warning() {
    echo -e "${YELLOW}⚠️  $1${NC}"
}

print_error() {
    echo -e "${RED}❌ $1${NC}"
}

# Function to check if Docker is running
check_docker() {
    if ! docker info >/dev/null 2>&1; then
        print_error "Docker is not running. Please start Docker Desktop and try again."
        exit 1
    fi
    print_success "Docker is running"
}

# Function to start infrastructure
start_infrastructure() {
    print_info "Starting infrastructure services (RabbitMQ, PostgreSQL, Redis, MinIO)..."
    docker compose -f docker-compose.infrastructure.yml up -d
    print_success "Infrastructure services started"
}

# Function to stop infrastructure
stop_infrastructure() {
    print_info "Stopping infrastructure services..."
    docker compose -f docker-compose.infrastructure.yml down
    print_success "Infrastructure services stopped"
}

# Function to start specific services
start_services() {
    local profiles="$1"
    print_info "Starting services with profiles: $profiles"
    docker compose -f docker-compose.services.yml --profile $profiles up --build -d
    print_success "Services started with profiles: $profiles"
}

# Function to stop all services
stop_services() {
    print_info "Stopping all application services..."
    docker compose -f docker-compose.services.yml down
    print_success "All application services stopped"
}

# Function to show running containers
show_status() {
    print_info "Current running containers:"
    docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"
}

# Function to show logs
show_logs() {
    local service="$1"
    if [ -z "$service" ]; then
        print_info "Showing logs for all infrastructure services..."
        docker compose -f docker-compose.infrastructure.yml logs -f
    else
        print_info "Showing logs for service: $service"
        docker compose -f docker-compose.services.yml logs -f "$service"
    fi
}

# Function to clean up everything
cleanup() {
    print_warning "This will stop and remove all containers, networks, and volumes."
    read -p "Are you sure? (y/N): " -n 1 -r
    echo
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        print_info "Cleaning up..."
        docker compose -f docker-compose.services.yml down -v
        docker compose -f docker-compose.infrastructure.yml down -v
        docker system prune -f
        print_success "Cleanup completed"
    else
        print_info "Cleanup cancelled"
    fi
}

# Function to show help
show_help() {
    echo "Usage: $0 [COMMAND] [OPTIONS]"
    echo ""
    echo "Commands:"
    echo "  infra                 Start infrastructure services only"
    echo "  stop-infra           Stop infrastructure services"
    echo "  services [profiles]  Start application services with specified profiles"
    echo "                       Profiles: user, payment, order, lead, filestorage, gateway"
    echo "                       Example: $0 services \"user payment\""
    echo "  stop-services        Stop all application services"
    echo "  status               Show running containers"
    echo "  logs [service]       Show logs (all if no service specified)"
    echo "  cleanup              Stop and remove all containers and volumes"
    echo "  help                 Show this help message"
    echo ""
    echo "Examples:"
    echo "  $0 infra                           # Start only infrastructure"
    echo "  $0 services \"user payment\"         # Start user and payment services"
    echo "  $0 services \"gateway user\"         # Start gateway and user services"
    echo "  $0 logs user-service               # Show logs for user service"
    echo ""
    echo "Development Workflow:"
    echo "  1. $0 infra                        # Start infrastructure"
    echo "  2. $0 services \"user payment\"      # Start dependencies"
    echo "  3. Run your active service locally via IDE"
    echo "  4. $0 logs                         # Monitor logs"
}

# Main script logic
case "$1" in
    "infra")
        check_docker
        start_infrastructure
        ;;
    "stop-infra")
        stop_infrastructure
        ;;
    "services")
        check_docker
        if [ -z "$2" ]; then
            print_error "Please specify profiles. Use: $0 services \"user payment\""
            exit 1
        fi
        # Replace spaces with commas for docker-compose
        profiles=$(echo "$2" | tr ' ' ',')
        start_services "$profiles"
        ;;
    "stop-services")
        stop_services
        ;;
    "status")
        show_status
        ;;
    "logs")
        show_logs "$2"
        ;;
    "cleanup")
        cleanup
        ;;
    "help"|"--help"|"-h"|"")
        show_help
        ;;
    *)
        print_error "Unknown command: $1"
        show_help
        exit 1
        ;;
esac
