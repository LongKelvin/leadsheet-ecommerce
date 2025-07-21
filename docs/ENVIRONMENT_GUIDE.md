# Development Environment Guide

This project supports three different development environments:

## 🏠 **Scenario 1: Pure Local Development**

**Use Case**: Everything running locally on your machine  
**File**: `.env.local`

### Configuration:
- **Database**: Local PostgreSQL installation
- **Services**: All running with `dotnet run`
- **URLs**: All localhost connections

### Setup:
```bash
# Install and start PostgreSQL, Redis, RabbitMQ, MinIO locally
# Then run services:
cd src/backend/UserService/UserService.Api
dotnet run --urls "http://localhost:5000"

cd src/backend/FileStorageService/FileStorageService.Api  
dotnet run --urls "http://localhost:5100"
```

---

## 🔀 **Scenario 2: Hybrid Development (RECOMMENDED FOR DEBUGGING)**

**Use Case**: Infrastructure in Docker + Application services locally  
**File**: `.env.local`  
**Best for**: Debugging, development, easy service restart

### Why This is Great:
✅ **Easy Debugging**: Set breakpoints, step through code  
✅ **Fast Restarts**: No Docker rebuild needed  
✅ **Easy Development**: Direct file changes, hot reload  
✅ **Real Infrastructure**: PostgreSQL, Redis etc. properly configured  

### Setup:
```bash
# 1. Start infrastructure services in Docker
.\devops\scripts\start-infrastructure.ps1

# 2. Start UserService locally for debugging
cd src/backend/UserService/UserService.Api
dotnet run --urls "http://localhost:5000"

# 3. Start FileStorageService locally for debugging  
cd src/backend/FileStorageService/FileStorageService.Api
dotnet run --urls "http://localhost:5100"
```

### Service Communication:
- **UserService** ↔ **FileStorageService**: `http://localhost:5000` ✅
- **Services** ↔ **PostgreSQL**: `localhost:5432` ✅  
- **Services** ↔ **Redis**: `localhost:6379` ✅
- **Services** ↔ **RabbitMQ**: `localhost:5672` ✅
- **Services** ↔ **MinIO**: `localhost:9000` ✅

---

## 🐳 **Scenario 3: Full Docker Deployment**

**Use Case**: Production-like testing, CI/CD  
**File**: `.env.docker`

### Configuration:
- **All services**: Running in Docker containers
- **Communication**: Docker internal networking
- **Access**: Via API Gateway

### Setup:
```bash
# Start everything in Docker
.\devops\scripts\start-docker.ps1

# Access via API Gateway:
# http://localhost:8000/users/
# http://localhost:8000/files/
```

---

## � **Comparison Table**

| Aspect | Pure Local | **Hybrid (Recommended)** | Full Docker |
|--------|------------|---------------------------|-------------|
| **Debugging** | ✅ Easy | ✅ Easy | ❌ Complex |
| **Setup Complexity** | ❌ High | ✅ Medium | ✅ Low |
| **Infrastructure** | Manual setup | 🐳 Docker | 🐳 Docker |
| **Service Restart** | ✅ Instant | ✅ Instant | ❌ Slow rebuild |
| **Production-like** | ❌ No | ✅ Partially | ✅ Yes |
| **Best for** | Simple dev | **Development & Debug** | Testing & CI/CD |

---

## 🚀 **Quick Start Commands**

### For Hybrid Development (Recommended):
```powershell
# Terminal 1: Start infrastructure
.\devops\scripts\start-infrastructure.ps1

# Terminal 2: Start UserService locally
cd src/backend/UserService/UserService.Api
dotnet run --urls "http://localhost:5000"

# Terminal 3: Start FileStorageService locally
cd src/backend/FileStorageService/FileStorageService.Api
dotnet run --urls "http://localhost:5100"
```

### For Full Docker:
```powershell
.\devops\scripts\start-docker.ps1
```

### To Stop Everything:
```powershell
.\devops\scripts\stop-services.ps1
```

---

## 🌐 **Service URLs by Environment**

### Hybrid Development:
- **UserService**: http://localhost:5000
- **FileStorageService**: http://localhost:5100  
- **PostgreSQL**: localhost:5432
- **pgAdmin**: http://localhost:5050
- **RabbitMQ Management**: http://localhost:15672
- **MinIO Console**: http://localhost:9001

### Full Docker:
- **API Gateway**: http://localhost:8000
- **All APIs**: http://localhost:8000/{service}/
- **Infrastructure**: Same as above

---

## 🔧 **Environment Detection**

The system automatically detects your environment:

1. **Docker Container**: `DOTNET_RUNNING_IN_CONTAINER=true`
2. **Hybrid**: Docker infrastructure running + local application
3. **Local**: Everything local

No manual configuration needed! 🎯
