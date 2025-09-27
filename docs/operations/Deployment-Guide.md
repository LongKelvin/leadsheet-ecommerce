# Deployment Guide

Comprehensive deployment guide for the LeadSheet E-commerce microservices platform.

## 📋 **Overview**

This guide covers deployment strategies, environments, and operational procedures for the LeadSheet E-commerce platform across development, staging, and production environments.

## 🏗️ **Architecture Overview**

### **Deployment Architecture**
```
┌─────────────────────────────────────────────────────────────┐
│                     Load Balancer                          │
│                   (nginx/cloudflare)                       │
└──────────────────┬──────────────────────────────────────────┘
                   │
┌─────────────────────────────────────────────────────────────┐
│                  API Gateway                               │
│                (Ocelot - Port 8000)                       │
└─────┬─────┬─────┬─────┬─────┬─────────────────────────────────┘
      │     │     │     │     │
   ┌──▼─┐ ┌─▼──┐ ┌▼───┐ ┌▼───┐ ┌▼────────┐
   │User│ │Lead│ │Pay │ │Ord │ │FileStore│
   │Svc │ │Svc │ │Svc │ │Svc │ │   Svc   │
   └────┘ └────┘ └────┘ └────┘ └─────────┘
      │     │     │     │     │
   ┌──▼─────▼─────▼─────▼─────▼─────────────────┐
   │           Infrastructure                   │
   │  PostgreSQL │ Redis │ MinIO │ RabbitMQ    │
   └────────────────────────────────────────────┘
```

## 🌍 **Environment Configuration**

### **Environment Types**

#### **Development**
- **Purpose**: Local development and testing
- **Infrastructure**: Docker Compose
- **Scaling**: Single instance per service
- **Data**: Sample/test data
- **SSL**: Self-signed certificates
- **Monitoring**: Basic logging

#### **Staging**
- **Purpose**: Pre-production testing
- **Infrastructure**: Docker Swarm/Kubernetes
- **Scaling**: 2 instances per service
- **Data**: Production-like anonymized data
- **SSL**: Let's Encrypt certificates
- **Monitoring**: Full observability stack

#### **Production**
- **Purpose**: Live customer environment
- **Infrastructure**: Kubernetes cluster
- **Scaling**: Auto-scaling based on load
- **Data**: Live customer data
- **SSL**: Commercial certificates
- **Monitoring**: Complete observability + alerting

### **Environment Variables by Environment**

#### **Development (.env)**
```bash
# Environment
ASPNETCORE_ENVIRONMENT=Development
DOTNET_ENVIRONMENT=Development

# Database
POSTGRES_HOST=localhost
POSTGRES_PORT=5432
POSTGRES_USER=postgres
POSTGRES_PASSWORD=developer_password
POSTGRES_DB=leadsheet_dev

# Message Broker
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USER=guest
RABBITMQ_PASSWORD=guest

# File Storage
MINIO_ENDPOINT=localhost:9000
MINIO_ACCESS_KEY=minioadmin
MINIO_SECRET_KEY=minioadmin
MINIO_BUCKET_NAME=leadsheet-files-dev

# Cache
REDIS_HOST=localhost
REDIS_PORT=6379
REDIS_PASSWORD=

# Security
JWT_SECRET_KEY=development_secret_key_min_64_chars_for_security
JWT_ISSUER=LeadSheetEcommerce
JWT_AUDIENCE=LeadSheetEcommerce

# External Services
STRIPE_PUBLIC_KEY=pk_test_...
STRIPE_SECRET_KEY=sk_test_...
STRIPE_WEBHOOK_SECRET=whsec_...

# Logging
LOG_LEVEL=Debug
```

#### **Staging (.env.staging)**
```bash
# Environment
ASPNETCORE_ENVIRONMENT=Staging
DOTNET_ENVIRONMENT=Staging

# Database
POSTGRES_HOST=postgres-staging.cluster.local
POSTGRES_PORT=5432
POSTGRES_USER=leadsheet_app
POSTGRES_PASSWORD=${POSTGRES_PASSWORD_SECRET}
POSTGRES_DB=leadsheet_staging

# Message Broker
RABBITMQ_HOST=rabbitmq-staging.cluster.local
RABBITMQ_PORT=5672
RABBITMQ_USER=leadsheet_app
RABBITMQ_PASSWORD=${RABBITMQ_PASSWORD_SECRET}

# File Storage
MINIO_ENDPOINT=minio-staging.cluster.local:9000
MINIO_ACCESS_KEY=${MINIO_ACCESS_KEY_SECRET}
MINIO_SECRET_KEY=${MINIO_SECRET_KEY_SECRET}
MINIO_BUCKET_NAME=leadsheet-files-staging

# Cache
REDIS_HOST=redis-staging.cluster.local
REDIS_PORT=6379
REDIS_PASSWORD=${REDIS_PASSWORD_SECRET}

# Security
JWT_SECRET_KEY=${JWT_SECRET_KEY_SECRET}
JWT_ISSUER=LeadSheetEcommerce
JWT_AUDIENCE=LeadSheetEcommerce

# External Services
STRIPE_PUBLIC_KEY=${STRIPE_PUBLIC_KEY_STAGING}
STRIPE_SECRET_KEY=${STRIPE_SECRET_KEY_STAGING}
STRIPE_WEBHOOK_SECRET=${STRIPE_WEBHOOK_SECRET_STAGING}

# Logging
LOG_LEVEL=Information
```

#### **Production (.env.production)**
```bash
# Environment
ASPNETCORE_ENVIRONMENT=Production
DOTNET_ENVIRONMENT=Production

# Database
POSTGRES_HOST=postgres-prod.cluster.local
POSTGRES_PORT=5432
POSTGRES_USER=leadsheet_app
POSTGRES_PASSWORD=${POSTGRES_PASSWORD_SECRET}
POSTGRES_DB=leadsheet_production

# Message Broker
RABBITMQ_HOST=rabbitmq-prod.cluster.local
RABBITMQ_PORT=5672
RABBITMQ_USER=leadsheet_app
RABBITMQ_PASSWORD=${RABBITMQ_PASSWORD_SECRET}

# File Storage
MINIO_ENDPOINT=minio-prod.cluster.local:9000
MINIO_ACCESS_KEY=${MINIO_ACCESS_KEY_SECRET}
MINIO_SECRET_KEY=${MINIO_SECRET_KEY_SECRET}
MINIO_BUCKET_NAME=leadsheet-files-production

# Cache
REDIS_HOST=redis-prod.cluster.local
REDIS_PORT=6379
REDIS_PASSWORD=${REDIS_PASSWORD_SECRET}

# Security
JWT_SECRET_KEY=${JWT_SECRET_KEY_SECRET}
JWT_ISSUER=LeadSheetEcommerce
JWT_AUDIENCE=LeadSheetEcommerce

# External Services
STRIPE_PUBLIC_KEY=${STRIPE_PUBLIC_KEY_LIVE}
STRIPE_SECRET_KEY=${STRIPE_SECRET_KEY_LIVE}
STRIPE_WEBHOOK_SECRET=${STRIPE_WEBHOOK_SECRET_LIVE}

# Logging
LOG_LEVEL=Warning

# Monitoring
JAEGER_AGENT_HOST=jaeger-agent.monitoring.svc.cluster.local
PROMETHEUS_ENDPOINT=http://prometheus.monitoring.svc.cluster.local:9090
```

## 🐳 **Docker Deployment**

### **Development Deployment**

#### **Infrastructure Only**
```bash
# Start only infrastructure services
docker-compose -f devops/docker-compose.yaml --profile infrastructure up -d

# Verify infrastructure health
docker-compose ps
docker-compose logs postgres redis minio rabbitmq
```

#### **Full Stack**
```bash
# Start all services
docker-compose -f devops/docker-compose.yaml --profile all up -d

# View logs
docker-compose logs -f apigateway userservice filestorage

# Scale specific service
docker-compose up -d --scale userservice=2
```

#### **Selective Services**
```bash
# Start specific services
docker-compose -f devops/docker-compose.yaml \
  --profile infrastructure \
  --profile gateway \
  --profile user \
  --profile filestorage up -d
```

### **Production Docker Compose**

#### **Production docker-compose.yml**
```yaml
version: '3.8'

services:
  # Infrastructure Services
  postgres:
    image: postgres:15-alpine
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      POSTGRES_DB: ${POSTGRES_DB}
    volumes:
      - postgres_data:/var/lib/postgresql/data
      - ./backups:/backups
    deploy:
      replicas: 1
      resources:
        limits:
          memory: 2G
          cpus: '1'
        reservations:
          memory: 1G
          cpus: '0.5'
      restart_policy:
        condition: on-failure
        delay: 5s
        max_attempts: 3
    networks:
      - backend
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U ${POSTGRES_USER}"]
      interval: 30s
      timeout: 10s
      retries: 3

  redis:
    image: redis:7-alpine
    command: redis-server --requirepass ${REDIS_PASSWORD}
    volumes:
      - redis_data:/data
    deploy:
      replicas: 1
      resources:
        limits:
          memory: 512M
          cpus: '0.5'
    networks:
      - backend
    healthcheck:
      test: ["CMD", "redis-cli", "--raw", "incr", "ping"]
      interval: 30s
      timeout: 10s
      retries: 3

  # Application Services
  apigateway:
    image: leadsheet/apigateway:${IMAGE_TAG:-latest}
    environment:
      - ASPNETCORE_ENVIRONMENT=${ASPNETCORE_ENVIRONMENT}
    env_file:
      - .env.production
    ports:
      - "80:8000"
      - "443:8001"
    deploy:
      replicas: 2
      resources:
        limits:
          memory: 512M
          cpus: '0.5'
      restart_policy:
        condition: on-failure
      update_config:
        parallelism: 1
        delay: 10s
        order: start-first
    networks:
      - frontend
      - backend
    depends_on:
      - userservice
      - filestorage
      - leadservice
      - paymentservice
      - orderservice

  userservice:
    image: leadsheet/userservice:${IMAGE_TAG:-latest}
    environment:
      - ASPNETCORE_ENVIRONMENT=${ASPNETCORE_ENVIRONMENT}
      - DOTNET_RUNNING_IN_CONTAINER=true
    env_file:
      - .env.production
    deploy:
      replicas: 3
      resources:
        limits:
          memory: 1G
          cpus: '1'
      restart_policy:
        condition: on-failure
      update_config:
        parallelism: 1
        delay: 10s
    networks:
      - backend
    depends_on:
      - postgres
      - redis
      - rabbitmq

volumes:
  postgres_data:
    driver: local
  redis_data:
    driver: local
  minio_data:
    driver: local

networks:
  frontend:
    driver: overlay
    attachable: true
  backend:
    driver: overlay
    attachable: true
```

## ☸️ **Kubernetes Deployment**

### **Kubernetes Manifests Structure**
```
k8s/
├── namespaces/
│   ├── leadsheet-dev.yaml
│   ├── leadsheet-staging.yaml
│   └── leadsheet-prod.yaml
├── infrastructure/
│   ├── postgres/
│   ├── redis/
│   ├── minio/
│   └── rabbitmq/
├── services/
│   ├── apigateway/
│   ├── userservice/
│   ├── filestorage/
│   ├── leadservice/
│   ├── paymentservice/
│   └── orderservice/
├── ingress/
│   ├── staging-ingress.yaml
│   └── production-ingress.yaml
└── monitoring/
    ├── prometheus/
    ├── grafana/
    └── jaeger/
```

### **Namespace Configuration**
```yaml
# k8s/namespaces/leadsheet-prod.yaml
apiVersion: v1
kind: Namespace
metadata:
  name: leadsheet-prod
  labels:
    environment: production
    project: leadsheet-ecommerce
---
apiVersion: v1
kind: ResourceQuota
metadata:
  name: compute-quota
  namespace: leadsheet-prod
spec:
  hard:
    requests.cpu: "10"
    requests.memory: 20Gi
    limits.cpu: "20"
    limits.memory: 40Gi
    persistentvolumeclaims: "10"
```

### **ConfigMap and Secrets**
```yaml
# k8s/services/userservice/configmap.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: userservice-config
  namespace: leadsheet-prod
data:
  appsettings.Production.json: |
    {
      "Services": {
        "FileStorageService": {
          "BaseUrl": "http://filestorage-service:5004"
        }
      },
      "Database": {
        "Host": "POSTGRES_HOST",
        "Port": "POSTGRES_PORT",
        "Database": "POSTGRES_DB",
        "Username": "POSTGRES_USER",
        "Password": "POSTGRES_PASSWORD"
      }
    }
---
apiVersion: v1
kind: Secret
metadata:
  name: userservice-secrets
  namespace: leadsheet-prod
type: Opaque
stringData:
  POSTGRES_HOST: postgres-service.leadsheet-prod.svc.cluster.local
  POSTGRES_PORT: "5432"
  POSTGRES_DB: leadsheet_production
  POSTGRES_USER: leadsheet_app
  POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
  JWT_SECRET_KEY: ${JWT_SECRET_KEY}
  RABBITMQ_HOST: rabbitmq-service.leadsheet-prod.svc.cluster.local
  RABBITMQ_USER: leadsheet_app
  RABBITMQ_PASSWORD: ${RABBITMQ_PASSWORD}
```

### **Service Deployment**
```yaml
# k8s/services/userservice/deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: userservice
  namespace: leadsheet-prod
  labels:
    app: userservice
    version: v1
spec:
  replicas: 3
  strategy:
    type: RollingUpdate
    rollingUpdate:
      maxUnavailable: 1
      maxSurge: 1
  selector:
    matchLabels:
      app: userservice
  template:
    metadata:
      labels:
        app: userservice
        version: v1
    spec:
      containers:
      - name: userservice
        image: leadsheet/userservice:${IMAGE_TAG}
        ports:
        - containerPort: 5000
          name: http
        env:
        - name: ASPNETCORE_ENVIRONMENT
          value: "Production"
        - name: DOTNET_RUNNING_IN_CONTAINER
          value: "true"
        envFrom:
        - secretRef:
            name: userservice-secrets
        volumeMounts:
        - name: config-volume
          mountPath: /app/appsettings.Production.json
          subPath: appsettings.Production.json
        resources:
          requests:
            memory: "512Mi"
            cpu: "250m"
          limits:
            memory: "1Gi"
            cpu: "500m"
        livenessProbe:
          httpGet:
            path: /health/live
            port: 5000
          initialDelaySeconds: 30
          periodSeconds: 30
          timeoutSeconds: 5
          failureThreshold: 3
        readinessProbe:
          httpGet:
            path: /health/ready
            port: 5000
          initialDelaySeconds: 5
          periodSeconds: 10
          timeoutSeconds: 5
          failureThreshold: 3
      volumes:
      - name: config-volume
        configMap:
          name: userservice-config
---
apiVersion: v1
kind: Service
metadata:
  name: userservice-service
  namespace: leadsheet-prod
  labels:
    app: userservice
spec:
  selector:
    app: userservice
  ports:
  - name: http
    port: 5000
    targetPort: 5000
  type: ClusterIP
```

### **Horizontal Pod Autoscaler**
```yaml
# k8s/services/userservice/hpa.yaml
apiVersion: autoscaling/v2
kind: HorizontalPodAutoscaler
metadata:
  name: userservice-hpa
  namespace: leadsheet-prod
spec:
  scaleTargetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: userservice
  minReplicas: 3
  maxReplicas: 10
  metrics:
  - type: Resource
    resource:
      name: cpu
      target:
        type: Utilization
        averageUtilization: 70
  - type: Resource
    resource:
      name: memory
      target:
        type: Utilization
        averageUtilization: 80
  behavior:
    scaleDown:
      stabilizationWindowSeconds: 300
      policies:
      - type: Percent
        value: 50
        periodSeconds: 60
    scaleUp:
      stabilizationWindowSeconds: 60
      policies:
      - type: Percent
        value: 100
        periodSeconds: 15
```

### **Ingress Configuration**
```yaml
# k8s/ingress/production-ingress.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: leadsheet-ingress
  namespace: leadsheet-prod
  annotations:
    kubernetes.io/ingress.class: "nginx"
    cert-manager.io/cluster-issuer: "letsencrypt-prod"
    nginx.ingress.kubernetes.io/ssl-redirect: "true"
    nginx.ingress.kubernetes.io/proxy-body-size: "50m"
    nginx.ingress.kubernetes.io/rate-limit: "100"
    nginx.ingress.kubernetes.io/rate-limit-window: "1m"
spec:
  tls:
  - hosts:
    - api.leadsheet.com
    secretName: leadsheet-tls
  rules:
  - host: api.leadsheet.com
    http:
      paths:
      - path: /
        pathType: Prefix
        backend:
          service:
            name: apigateway-service
            port:
              number: 8000
```

## 🚀 **CI/CD Pipeline**

### **GitHub Actions Workflow**
```yaml
# .github/workflows/deploy.yml
name: Build and Deploy

on:
  push:
    branches: [main, develop]
  pull_request:
    branches: [main]

env:
  REGISTRY: ghcr.io
  IMAGE_NAME: ${{ github.repository }}

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
    - uses: actions/checkout@v4
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: '9.0.x'
    
    - name: Restore dependencies
      run: dotnet restore
    
    - name: Build
      run: dotnet build --no-restore
    
    - name: Test
      run: dotnet test --no-build --verbosity normal

  build:
    needs: test
    runs-on: ubuntu-latest
    strategy:
      matrix:
        service: [apigateway, userservice, filestorage, leadservice, paymentservice, orderservice]
    steps:
    - uses: actions/checkout@v4
    
    - name: Log in to Container Registry
      uses: docker/login-action@v2
      with:
        registry: ${{ env.REGISTRY }}
        username: ${{ github.actor }}
        password: ${{ secrets.GITHUB_TOKEN }}
    
    - name: Extract metadata
      id: meta
      uses: docker/metadata-action@v4
      with:
        images: ${{ env.REGISTRY }}/${{ env.IMAGE_NAME }}/${{ matrix.service }}
        tags: |
          type=ref,event=branch
          type=ref,event=pr
          type=sha,prefix={{branch}}-
    
    - name: Build and push Docker image
      uses: docker/build-push-action@v4
      with:
        context: ./src/backend/${{ matrix.service }}
        push: true
        tags: ${{ steps.meta.outputs.tags }}
        labels: ${{ steps.meta.outputs.labels }}

  deploy-staging:
    needs: build
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/develop'
    environment: staging
    steps:
    - uses: actions/checkout@v4
    
    - name: Deploy to Staging
      run: |
        # Update Kubernetes manifests with new image tags
        export IMAGE_TAG=${{ github.sha }}
        envsubst < k8s/services/userservice/deployment.yaml | kubectl apply -f -
        kubectl rollout status deployment/userservice -n leadsheet-staging

  deploy-production:
    needs: build
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/main'
    environment: production
    steps:
    - uses: actions/checkout@v4
    
    - name: Deploy to Production
      run: |
        export IMAGE_TAG=${{ github.sha }}
        envsubst < k8s/services/userservice/deployment.yaml | kubectl apply -f -
        kubectl rollout status deployment/userservice -n leadsheet-prod
```

### **Deployment Scripts**

#### **Deploy Script**
```bash
#!/bin/bash
# devops/scripts/deploy.sh

set -euo pipefail

ENVIRONMENT=${1:-staging}
IMAGE_TAG=${2:-latest}
NAMESPACE="leadsheet-${ENVIRONMENT}"

echo "Deploying to ${ENVIRONMENT} environment..."
echo "Image tag: ${IMAGE_TAG}"
echo "Namespace: ${NAMESPACE}"

# Verify kubectl context
CURRENT_CONTEXT=$(kubectl config current-context)
echo "Current kubectl context: ${CURRENT_CONTEXT}"

# Apply secrets and configmaps
echo "Applying secrets and configmaps..."
kubectl apply -f k8s/namespaces/leadsheet-${ENVIRONMENT}.yaml
kubectl apply -f k8s/infrastructure/ -n ${NAMESPACE}

# Deploy services with image tag
echo "Deploying services..."
export IMAGE_TAG=${IMAGE_TAG}
for service_dir in k8s/services/*/; do
    service_name=$(basename "$service_dir")
    echo "Deploying ${service_name}..."
    
    envsubst < "${service_dir}/deployment.yaml" | kubectl apply -f -
    kubectl apply -f "${service_dir}/service.yaml" -n ${NAMESPACE}
    kubectl apply -f "${service_dir}/hpa.yaml" -n ${NAMESPACE} || true
done

# Apply ingress
kubectl apply -f k8s/ingress/${ENVIRONMENT}-ingress.yaml

# Wait for rollout
echo "Waiting for deployments to be ready..."
kubectl rollout status deployment/apigateway -n ${NAMESPACE}
kubectl rollout status deployment/userservice -n ${NAMESPACE}
kubectl rollout status deployment/filestorage -n ${NAMESPACE}

echo "Deployment completed successfully!"

# Run health checks
echo "Running health checks..."
bash devops/scripts/health-check.sh ${ENVIRONMENT}
```

#### **Health Check Script**
```bash
#!/bin/bash
# devops/scripts/health-check.sh

ENVIRONMENT=${1:-staging}
NAMESPACE="leadsheet-${ENVIRONMENT}"

echo "Running health checks for ${ENVIRONMENT} environment..."

SERVICES=("apigateway" "userservice" "filestorage" "leadservice" "paymentservice" "orderservice")

for service in "${SERVICES[@]}"; do
    echo "Checking ${service}..."
    
    # Wait for pods to be ready
    kubectl wait --for=condition=ready pod -l app=${service} -n ${NAMESPACE} --timeout=300s
    
    # Check health endpoint
    POD_NAME=$(kubectl get pods -l app=${service} -n ${NAMESPACE} -o jsonpath='{.items[0].metadata.name}')
    
    if kubectl exec ${POD_NAME} -n ${NAMESPACE} -- curl -f http://localhost:5000/health/ready; then
        echo "✅ ${service} is healthy"
    else
        echo "❌ ${service} is not healthy"
        kubectl logs ${POD_NAME} -n ${NAMESPACE} --tail=50
        exit 1
    fi
done

echo "✅ All services are healthy!"
```

## 📊 **Monitoring and Observability**

### **Prometheus Configuration**
```yaml
# k8s/monitoring/prometheus/config.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: prometheus-config
  namespace: monitoring
data:
  prometheus.yml: |
    global:
      scrape_interval: 15s
      evaluation_interval: 15s
    
    rule_files:
      - "leadsheet_rules.yml"
    
    alerting:
      alertmanagers:
        - static_configs:
            - targets:
              - alertmanager:9093
    
    scrape_configs:
      - job_name: 'kubernetes-pods'
        kubernetes_sd_configs:
          - role: pod
        relabel_configs:
          - source_labels: [__meta_kubernetes_pod_annotation_prometheus_io_scrape]
            action: keep
            regex: true
          - source_labels: [__meta_kubernetes_pod_annotation_prometheus_io_path]
            action: replace
            target_label: __metrics_path__
            regex: (.+)
      
      - job_name: 'leadsheet-services'
        static_configs:
          - targets:
            - 'userservice-service.leadsheet-prod:5000'
            - 'filestorage-service.leadsheet-prod:5004'
            - 'leadservice-service.leadsheet-prod:5001'
```

### **Grafana Dashboards**
```yaml
# k8s/monitoring/grafana/dashboards.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: grafana-dashboards
  namespace: monitoring
data:
  leadsheet-overview.json: |
    {
      "dashboard": {
        "id": null,
        "title": "LeadSheet E-commerce Overview",
        "panels": [
          {
            "title": "Request Rate",
            "type": "graph",
            "targets": [
              {
                "expr": "sum(rate(http_requests_total[5m])) by (service)"
              }
            ]
          },
          {
            "title": "Error Rate",
            "type": "graph",
            "targets": [
              {
                "expr": "sum(rate(http_requests_total{status_code=~\"5..\"}[5m])) by (service)"
              }
            ]
          }
        ]
      }
    }
```

## 🔧 **Database Management**

### **Database Migration Strategy**
```bash
#!/bin/bash
# devops/scripts/migrate-database.sh

ENVIRONMENT=${1:-staging}
SERVICE=${2:-all}

echo "Running database migrations for ${ENVIRONMENT}..."

if [ "$SERVICE" = "all" ] || [ "$SERVICE" = "userservice" ]; then
    echo "Migrating UserService database..."
    kubectl exec -it deployment/userservice -n leadsheet-${ENVIRONMENT} -- \
        dotnet ef database update --connection "Host=${POSTGRES_HOST};Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}"
fi

if [ "$SERVICE" = "all" ] || [ "$SERVICE" = "filestorage" ]; then
    echo "Migrating FileStorageService database..."
    kubectl exec -it deployment/filestorage -n leadsheet-${ENVIRONMENT} -- \
        dotnet ef database update --connection "Host=${POSTGRES_HOST};Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD}"
fi

echo "Database migrations completed!"
```

### **Backup Strategy**
```bash
#!/bin/bash
# devops/scripts/backup-database.sh

ENVIRONMENT=${1:-production}
TIMESTAMP=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR="/backups/${ENVIRONMENT}"

echo "Creating database backup for ${ENVIRONMENT}..."

# Create backup directory
mkdir -p ${BACKUP_DIR}

# Backup PostgreSQL
kubectl exec deployment/postgres -n leadsheet-${ENVIRONMENT} -- \
    pg_dump -U ${POSTGRES_USER} ${POSTGRES_DB} > \
    ${BACKUP_DIR}/postgres_backup_${TIMESTAMP}.sql

# Backup MinIO
kubectl exec deployment/minio -n leadsheet-${ENVIRONMENT} -- \
    mc mirror leadsheet-files /backups/minio_${TIMESTAMP}/

# Compress backups
tar -czf ${BACKUP_DIR}/complete_backup_${TIMESTAMP}.tar.gz \
    ${BACKUP_DIR}/postgres_backup_${TIMESTAMP}.sql \
    ${BACKUP_DIR}/minio_${TIMESTAMP}/

echo "Backup completed: complete_backup_${TIMESTAMP}.tar.gz"
```

## 🚨 **Disaster Recovery**

### **Recovery Procedures**

#### **Service Recovery**
```bash
# Restart failed service
kubectl rollout restart deployment/userservice -n leadsheet-prod

# Scale up service
kubectl scale deployment/userservice --replicas=5 -n leadsheet-prod

# Emergency rollback
kubectl rollout undo deployment/userservice -n leadsheet-prod
```

#### **Database Recovery**
```bash
# Restore from backup
kubectl exec -i deployment/postgres -n leadsheet-prod -- \
    psql -U ${POSTGRES_USER} -d ${POSTGRES_DB} < postgres_backup_20240115_103000.sql

# Verify data integrity
kubectl exec deployment/postgres -n leadsheet-prod -- \
    psql -U ${POSTGRES_USER} -d ${POSTGRES_DB} -c "SELECT COUNT(*) FROM users;"
```

## 🔗 **Related Documentation**

- [Monitoring and Logging](Monitoring-Logging.md) - Observability setup
- [Database Management](Database-Management.md) - Database operations
- [Constants and Configuration](../reference/Constants-and-Configuration.md) - Configuration patterns
