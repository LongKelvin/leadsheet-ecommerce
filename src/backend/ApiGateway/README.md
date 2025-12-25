# ApiGateway

## Overview
Central API Gateway for leadsheet-ecommerce microservices. Routes requests to UserService, FileStorageService, LeadSheetService, PaymentService, and OrderService using Ocelot.

## Features
- Centralized routing
- Serilog logging (console + file)
- Easy Docker deployment
- JWT authentication ready (add config as needed)

## Usage

### Build and Run (Docker Compose)
```sh
docker-compose up --build
```

### Local Development
```sh
dotnet run
```

### API Endpoints
- `/users/*` → UserService
- `/files/*` → FileStorageService
- `/leadsheet/*` → LeadSheetService
- `/payment/*` → PaymentService
- `/order/*` → OrderService

## Configuration
- Routing: `ocelot.json`
- Logging: `serilog.json`
