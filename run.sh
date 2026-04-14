#!/bin/bash

# =============================================================================
# Document Management System - Startup Script
# =============================================================================
# This script builds and starts all services with proper health checking
# and provides easy access URLs for the application
# =============================================================================

set -e

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Print colored message
print_message() {
    echo -e "${GREEN}[INFO]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARN]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

print_header() {
    echo -e "\n${BLUE}========================================${NC}"
    echo -e "${BLUE}$1${NC}"
    echo -e "${BLUE}========================================${NC}\n"
}

# Check if Docker is installed
check_docker() {
    if ! command -v docker &> /dev/null; then
        print_error "Docker is not installed. Please install Docker first."
        exit 1
    fi

    if ! command -v docker-compose &> /dev/null && ! command -v docker &> /dev/null; then
        print_error "Docker Compose is not installed. Please install Docker Compose first."
        exit 1
    fi

    # Check if Docker daemon is running
    if ! docker info &> /dev/null; then
        print_error "Docker daemon is not running. Please start Docker first."
        exit 1
    fi

    print_message "Docker is installed and running."
}

# Create .env from .env.example if it doesn't exist
setup_environment() {
    if [ ! -f .env ]; then
        if [ -f .env.example ]; then
            cp .env.example .env
            print_message ".env created from .env.example"
            print_warning "Please edit .env file with your configuration before running the application."
        else
            print_error ".env.example not found. Cannot create .env file."
            exit 1
        fi
    else
        print_message ".env file already exists."
    fi
}

# Stop existing containers
stop_containers() {
    print_message "Stopping existing containers..."
    docker-compose down --remove-orphans 2>/dev/null || true
}

# Build and start services
start_services() {
    print_header "Building and starting services..."
    
    # Build all services
    print_message "Building Docker images..."
    docker-compose build --parallel
    
    # Start services
    print_message "Starting containers..."
    docker-compose up -d
    
    print_message "All services started."
}

# Wait for services to be healthy
wait_for_health() {
    print_header "Waiting for services to be healthy..."
    
    local services=("oracle-db" "redis" "backend" "frontend")
    local max_attempts=60
    local attempt=0
    
    for service in "${services[@]}"; do
        print_message "Checking $service..."
        attempt=0
        while [ $attempt -lt $max_attempts ]; do
            if docker-compose ps $service | grep -q "healthy"; then
                print_message "$service is healthy!"
                break
            fi
            sleep 2
            attempt=$((attempt + 1))
        done
        
        if [ $attempt -eq $max_attempts ]; then
            print_error "$service failed to become healthy. Check logs with: docker-compose logs $service"
            # Show logs for failed service
            docker-compose logs --tail=50 $service
            exit 1
        fi
    done
}

# Print access information
print_access_info() {
    print_header "Application Ready!"
    
    echo -e "Access URLs:"
    echo -e "  ${GREEN}Frontend UI:${NC}   http://localhost:5173"
    echo -e "  ${GREEN}Backend API:${NC}   http://localhost:5000"
    echo -e "  ${GREEN}API Docs:${NC}      http://localhost:5000/swagger"
    echo -e ""
    echo -e "Default credentials:"
    echo -e "  ${GREEN}Username:${NC} admin"
    echo -e "  ${GREEN}Password:${NC} Admin123!"
    echo -e ""
    echo -e "Useful commands:"
    echo -e "  ${YELLOW}View logs:${NC}        docker-compose logs -f [service]"
    echo -e "  ${YELLOW}Stop services:${NC}    docker-compose down"
    echo -e "  ${YELLOW}Restart:${NC}          ./run.sh"
    echo -e ""
}

# Main execution
main() {
    print_header "Document Management System - Startup"
    
    check_docker
    setup_environment
    stop_containers
    start_services
    wait_for_health
    print_access_info
}

# Run main function
main "$@"
