#!/bin/bash

# LeadSheet E-commerce Local Service Runner (Bash Version)
# This script runs .NET services locally based on profiles

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Service configurations
declare -A SERVICES=(
    ["gateway"]="API Gateway|src/backend/ApiGateway|ApiGateway.csproj|5041"
    ["user"]="User Service|src/backend/UserService/UserService.Api|UserService.Api.csproj|5134"
    ["filestorage"]="File Storage Service|src/backend/FileStorageService/FileStorageService.Api|FileStorageService.Api.csproj|5240"
    ["payment"]="Payment Service|src/backend/PaymentService/PaymentService.Api|PaymentService.Api.csproj|5085"
    ["order"]="Order Service|src/backend/OrderService/OrderService.Api|OrderService.Api.csproj|5141"
    ["lead"]="Lead Service|src/backend/LeadService/LeadService.Api|LeadService.Api.csproj|5094"
)

print_color() {
    local color=$1
    local message=$2
    echo -e "${color}${message}${NC}"
}

show_usage() {
    echo ""
    print_color $CYAN "🏗️  LeadSheet E-commerce Local Service Runner"
    print_color $CYAN "============================================="
    echo ""
    echo "Usage: $0 <profile1> [profile2] [profile3] ..."
    echo ""
    echo "Available profiles:"
    for profile in "${!SERVICES[@]}"; do
        IFS='|' read -r name path project port <<< "${SERVICES[$profile]}"
        printf "  %-12s - %s (Port: %s)\n" "$profile" "$name" "$port"
    done
    echo ""
    echo "Special profiles:"
    echo "  all          - All services"
    echo ""
    echo "Examples:"
    echo "  $0 user gateway              # Run User Service and API Gateway"
    echo "  $0 filestorage user          # Run File Storage and User Service (good for debugging)"
    echo "  $0 all                       # Run all services"
    echo ""
}

validate_service() {
    local profile=$1
    local service_info="${SERVICES[$profile]}"
    
    if [[ -z "$service_info" ]]; then
        print_color $RED "❌ Unknown profile: $profile"
        return 1
    fi
    
    IFS='|' read -r name path project port <<< "$service_info"
    local project_path="$(dirname "$0")/../../$path/$project"
    
    if [[ ! -f "$project_path" ]]; then
        print_color $RED "❌ Project not found: $project_path"
        return 1
    fi
    
    return 0
}

start_service() {
    local profile=$1
    local service_info="${SERVICES[$profile]}"
    
    IFS='|' read -r name path project port <<< "$service_info"
    local service_path="$(dirname "$0")/../../$path"
    local absolute_path=$(cd "$service_path" && pwd)
    
    print_color $GREEN "🚀 Starting $name on port $port..."
    
    # Start service in a new terminal window
    if command -v gnome-terminal &> /dev/null; then
        # Linux with GNOME
        gnome-terminal --title="$name" -- bash -c "cd '$absolute_path' && echo '🔧 Starting $name...' && dotnet run --project '$project'; exec bash"
    elif command -v konsole &> /dev/null; then
        # Linux with KDE
        konsole --new-tab --title "$name" -e bash -c "cd '$absolute_path' && echo '🔧 Starting $name...' && dotnet run --project '$project'; exec bash"
    elif command -v xterm &> /dev/null; then
        # Generic X11 terminal
        xterm -title "$name" -e bash -c "cd '$absolute_path' && echo '🔧 Starting $name...' && dotnet run --project '$project'; exec bash" &
    elif [[ "$OSTYPE" == "darwin"* ]]; then
        # macOS
        osascript -e "tell app \"Terminal\" to do script \"cd '$absolute_path' && echo '🔧 Starting $name...' && dotnet run --project '$project'\""
    else
        # Fallback: run in background with output to log file
        local log_file="/tmp/leadsheet-$profile.log"
        print_color $YELLOW "⚠️  No suitable terminal found. Starting in background..."
        print_color $YELLOW "📝 Logs will be written to: $log_file"
        (cd "$absolute_path" && dotnet run --project "$project" > "$log_file" 2>&1 &)
    fi
    
    print_color $GREEN "✅ $name started"
    print_color $BLUE "🌐 Service URL: https://localhost:$port"
}

# Main script
if [[ $# -eq 0 ]]; then
    show_usage
    exit 1
fi

print_color $CYAN "🏗️  LeadSheet E-commerce Local Service Runner"
print_color $CYAN "============================================="

# Handle 'all' profile
profiles=("$@")
if [[ " ${profiles[*]} " =~ " all " ]]; then
    profiles=($(printf '%s\n' "${!SERVICES[@]}" | sort))
    print_color $YELLOW "🔄 Running all services..."
fi

# Validate all profiles first
valid_profiles=()
for profile in "${profiles[@]}"; do
    profile=$(echo "$profile" | tr '[:upper:]' '[:lower:]')
    if validate_service "$profile"; then
        valid_profiles+=("$profile")
    fi
done

if [[ ${#valid_profiles[@]} -eq 0 ]]; then
    print_color $RED "❌ No valid profiles to run!"
    show_usage
    exit 1
fi

# Show what will be started
echo ""
print_color $BLUE "📦 Services to start:"
for profile in "${valid_profiles[@]}"; do
    IFS='|' read -r name path project port <<< "${SERVICES[$profile]}"
    printf "   • %-20s - Port: %s - URL: https://localhost:%s\n" "$name" "$port" "$port"
done

# Confirm before starting
echo ""
read -p "Do you want to start these services? (y/N): " -n 1 -r
echo ""
if [[ ! $REPLY =~ ^[Yy]$ ]]; then
    print_color $YELLOW "❌ Operation cancelled by user"
    exit 0
fi

# Start services
echo ""
print_color $GREEN "🚀 Starting services..."
for profile in "${valid_profiles[@]}"; do
    start_service "$profile"
    sleep 2  # Brief delay between service starts
done

echo ""
print_color $GREEN "✅ Successfully started ${#valid_profiles[@]} service(s)"
echo ""
print_color $BLUE "💡 Tips:"
print_color $YELLOW "   • Each service runs in its own terminal window"
print_color $YELLOW "   • Close the terminal windows to stop the services"
print_color $YELLOW "   • Use Ctrl+C in each window to gracefully stop services"
echo ""
print_color $GREEN "🎯 Happy debugging!"
