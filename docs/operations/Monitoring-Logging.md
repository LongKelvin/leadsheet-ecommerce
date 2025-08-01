# Monitoring and Logging

Comprehensive observability guide for the LeadSheet E-commerce microservices platform.

## 📋 **Overview**

This document covers monitoring, logging, metrics, tracing, and alerting strategies for maintaining operational excellence across all microservices.

## 🏗️ **Observability Architecture**

```
┌─────────────────────────────────────────────────────────────┐
│                    Users/Developers                        │
└─────────────┬───────────────┬───────────────┬───────────────┘
              │               │               │
    ┌─────────▼────────┐ ┌───▼────────┐ ┌────▼─────────┐
    │     Grafana      │ │   Jaeger   │ │ AlertManager │
    │   (Dashboards)   │ │ (Tracing)  │ │  (Alerts)    │
    └─────────┬────────┘ └───┬────────┘ └────┬─────────┘
              │               │               │
    ┌─────────▼────────┐ ┌───▼────────┐ ┌────▼─────────┐
    │   Prometheus     │ │   Jaeger   │ │ Prometheus   │
    │   (Metrics)      │ │ Collector  │ │  (Rules)     │
    └─────────┬────────┘ └───┬────────┘ └────┬─────────┘
              │               │               │
┌─────────────▼───────────────▼───────────────▼─────────────┐
│                    Microservices                         │
│  ┌─────────┐ ┌─────────┐ ┌─────────┐ ┌─────────────────┐  │
│  │  User   │ │  Lead   │ │Payment  │ │  FileStorage    │  │
│  │ Service │ │ Service │ │Service  │ │    Service      │  │
│  └─────────┘ └─────────┘ └─────────┘ └─────────────────┘  │
└─────────────┬───────────────┬───────────────┬─────────────┘
              │               │               │
    ┌─────────▼────────┐ ┌───▼────────┐ ┌────▼─────────┐
    │      Loki        │ │ OpenTelemetry│ │  Metrics    │
    │   (Logs)         │ │   (Traces)   │ │ Exporters   │
    └──────────────────┘ └─────────────┘ └─────────────┘
```

## 📊 **Metrics and Monitoring**

### **Prometheus Configuration**

#### **Prometheus Deployment**
```yaml
# k8s/monitoring/prometheus/deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: prometheus
  namespace: monitoring
spec:
  replicas: 1
  selector:
    matchLabels:
      app: prometheus
  template:
    metadata:
      labels:
        app: prometheus
    spec:
      containers:
      - name: prometheus
        image: prom/prometheus:v2.40.0
        ports:
        - containerPort: 9090
        volumeMounts:
        - name: config-volume
          mountPath: /etc/prometheus
        - name: storage-volume
          mountPath: /prometheus
        command:
        - /bin/prometheus
        - --config.file=/etc/prometheus/prometheus.yml
        - --storage.tsdb.path=/prometheus
        - --web.console.libraries=/usr/share/prometheus/console_libraries
        - --web.console.templates=/usr/share/prometheus/consoles
        - --storage.tsdb.retention.time=15d
        - --web.enable-lifecycle
        resources:
          requests:
            memory: "2Gi"
            cpu: "500m"
          limits:
            memory: "4Gi"
            cpu: "1000m"
      volumes:
      - name: config-volume
        configMap:
          name: prometheus-config
      - name: storage-volume
        persistentVolumeClaim:
          claimName: prometheus-storage
```

#### **Prometheus Configuration**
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
      - "/etc/prometheus/rules/*.yml"
    
    alerting:
      alertmanagers:
        - static_configs:
            - targets:
              - alertmanager:9093
    
    scrape_configs:
      # Kubernetes API Server
      - job_name: 'kubernetes-apiservers'
        kubernetes_sd_configs:
        - role: endpoints
        scheme: https
        tls_config:
          ca_file: /var/run/secrets/kubernetes.io/serviceaccount/ca.crt
        bearer_token_file: /var/run/secrets/kubernetes.io/serviceaccount/token
        relabel_configs:
        - source_labels: [__meta_kubernetes_namespace, __meta_kubernetes_service_name, __meta_kubernetes_endpoint_port_name]
          action: keep
          regex: default;kubernetes;https
      
      # Kubernetes Pods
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
        - source_labels: [__address__, __meta_kubernetes_pod_annotation_prometheus_io_port]
          action: replace
          regex: ([^:]+)(?::\d+)?;(\d+)
          replacement: $1:$2
          target_label: __address__
        - action: labelmap
          regex: __meta_kubernetes_pod_label_(.+)
        - source_labels: [__meta_kubernetes_namespace]
          action: replace
          target_label: kubernetes_namespace
        - source_labels: [__meta_kubernetes_pod_name]
          action: replace
          target_label: kubernetes_pod_name
      
      # LeadSheet Services
      - job_name: 'leadsheet-services'
        static_configs:
          - targets:
            - 'userservice-service.leadsheet-prod:5000'
            - 'filestorage-service.leadsheet-prod:5004'
            - 'leadservice-service.leadsheet-prod:5001'
            - 'paymentservice-service.leadsheet-prod:5002'
            - 'orderservice-service.leadsheet-prod:5003'
            - 'apigateway-service.leadsheet-prod:8000'
        metrics_path: /metrics
        scrape_interval: 10s
      
      # Infrastructure
      - job_name: 'postgres'
        static_configs:
          - targets: ['postgres-exporter:9187']
      
      - job_name: 'redis'
        static_configs:
          - targets: ['redis-exporter:9121']
      
      - job_name: 'rabbitmq'
        static_configs:
          - targets: ['rabbitmq:15692']

  rules.yml: |
    groups:
    - name: leadsheet.rules
      rules:
      # Service Availability
      - alert: ServiceDown
        expr: up == 0
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "Service {{ $labels.instance }} is down"
          description: "{{ $labels.instance }} of job {{ $labels.job }} has been down for more than 1 minute."
      
      # High Error Rate
      - alert: HighErrorRate
        expr: (sum(rate(http_requests_total{status_code=~"5.."}[5m])) by (service) / sum(rate(http_requests_total[5m])) by (service)) > 0.05
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "High error rate on {{ $labels.service }}"
          description: "Error rate is {{ $value | humanizePercentage }} for {{ $labels.service }}"
      
      # High Latency
      - alert: HighLatency
        expr: histogram_quantile(0.95, sum(rate(http_request_duration_seconds_bucket[5m])) by (le, service)) > 1
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "High latency on {{ $labels.service }}"
          description: "95th percentile latency is {{ $value }}s for {{ $labels.service }}"
      
      # High Memory Usage
      - alert: HighMemoryUsage
        expr: (container_memory_working_set_bytes / container_spec_memory_limit_bytes) > 0.8
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "High memory usage for {{ $labels.pod }}"
          description: "Memory usage is {{ $value | humanizePercentage }} for {{ $labels.pod }}"
      
      # Database Connection Issues
      - alert: DatabaseConnectionFailure
        expr: increase(database_connection_errors_total[5m]) > 5
        for: 2m
        labels:
          severity: critical
        annotations:
          summary: "Database connection failures detected"
          description: "{{ $value }} database connection failures in the last 5 minutes"
```

### **Service Metrics Implementation**

#### **Metrics Registration in Services**
```csharp
// Shared.Infrastructure/Metrics/MetricsCollector.cs
public static class MetricsCollector
{
    // Request metrics
    public static readonly Counter RequestsTotal = Metrics
        .CreateCounter("http_requests_total", "Total HTTP requests", new[] { "method", "endpoint", "status_code", "service" });
    
    public static readonly Histogram RequestDuration = Metrics
        .CreateHistogram("http_request_duration_seconds", "HTTP request duration", new[] { "method", "endpoint", "service" });
    
    // Business metrics
    public static readonly Counter UserRegistrations = Metrics
        .CreateCounter("user_registrations_total", "Total user registrations", new[] { "source" });
    
    public static readonly Counter FileUploads = Metrics
        .CreateCounter("file_uploads_total", "Total file uploads", new[] { "purpose", "success" });
    
    public static readonly Histogram FileUploadDuration = Metrics
        .CreateHistogram("file_upload_duration_seconds", "File upload duration", new[] { "purpose" });
    
    public static readonly Counter OrdersCreated = Metrics
        .CreateCounter("orders_created_total", "Total orders created", new[] { "status" });
    
    public static readonly Gauge ActiveUsers = Metrics
        .CreateGauge("active_users", "Currently active users");
    
    // Infrastructure metrics
    public static readonly Counter DatabaseQueries = Metrics
        .CreateCounter("database_queries_total", "Total database queries", new[] { "operation", "table", "success" });
    
    public static readonly Histogram DatabaseQueryDuration = Metrics
        .CreateHistogram("database_query_duration_seconds", "Database query duration", new[] { "operation", "table" });
    
    public static readonly Counter EventsPublished = Metrics
        .CreateCounter("events_published_total", "Total events published", new[] { "event_type", "success" });
    
    public static readonly Counter EventsConsumed = Metrics
        .CreateCounter("events_consumed_total", "Total events consumed", new[] { "event_type", "success" });
}
```

#### **Metrics Middleware**
```csharp
// Shared.Infrastructure/Middleware/MetricsMiddleware.cs
public class MetricsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<MetricsMiddleware> _logger;

    public MetricsMiddleware(RequestDelegate next, ILogger<MetricsMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var serviceName = Environment.GetEnvironmentVariable("SERVICE_NAME") ?? "unknown";
        
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            
            var method = context.Request.Method;
            var endpoint = GetEndpointPattern(context);
            var statusCode = context.Response.StatusCode.ToString();
            
            // Record request metrics
            MetricsCollector.RequestsTotal
                .WithLabels(method, endpoint, statusCode, serviceName)
                .Inc();
            
            MetricsCollector.RequestDuration
                .WithLabels(method, endpoint, serviceName)
                .Observe(stopwatch.Elapsed.TotalSeconds);
            
            _logger.LogDebug("Request {Method} {Endpoint} completed in {Duration}ms with status {StatusCode}",
                method, endpoint, stopwatch.ElapsedMilliseconds, statusCode);
        }
    }

    private static string GetEndpointPattern(HttpContext context)
    {
        return context.GetEndpoint()?.DisplayName ?? context.Request.Path.Value ?? "unknown";
    }
}
```

#### **Business Metrics in Handlers**
```csharp
// UserService.Application/Features/Auth/Register/RegisterUserHandler.cs
public class RegisterUserHandler : IRequestHandler<RegisterUserCommand, Result<UserResponseDto>>
{
    public async Task<Result<UserResponseDto>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            // Registration logic...
            var user = new User(request.Email, hashedPassword, request.FirstName, request.LastName);
            await _userRepository.SaveAsync(user, cancellationToken);
            
            // Record successful registration
            MetricsCollector.UserRegistrations
                .WithLabels("web")
                .Inc();
            
            _logger.LogInformation("User {Email} registered successfully in {Duration}ms", 
                request.Email, stopwatch.ElapsedMilliseconds);
            
            return Result<UserResponseDto>.Success(UserMapper.ToResponseDto(user));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register user {Email}", request.Email);
            return Result<UserResponseDto>.Failure("Registration failed");
        }
    }
}
```

### **Grafana Dashboards**

#### **Service Overview Dashboard**
```json
{
  "dashboard": {
    "id": null,
    "title": "LeadSheet E-commerce - Service Overview",
    "tags": ["leadsheet", "microservices"],
    "timezone": "UTC",
    "panels": [
      {
        "id": 1,
        "title": "Request Rate",
        "type": "graph",
        "targets": [
          {
            "expr": "sum(rate(http_requests_total[5m])) by (service)",
            "legendFormat": "{{ service }}"
          }
        ],
        "yAxes": [
          {
            "label": "Requests/sec",
            "min": 0
          }
        ],
        "gridPos": {
          "h": 8,
          "w": 12,
          "x": 0,
          "y": 0
        }
      },
      {
        "id": 2,
        "title": "Error Rate",
        "type": "graph",
        "targets": [
          {
            "expr": "sum(rate(http_requests_total{status_code=~\"5..\"}[5m])) by (service)",
            "legendFormat": "{{ service }} errors"
          }
        ],
        "yAxes": [
          {
            "label": "Errors/sec",
            "min": 0
          }
        ],
        "gridPos": {
          "h": 8,
          "w": 12,
          "x": 12,
          "y": 0
        }
      },
      {
        "id": 3,
        "title": "Response Time (95th percentile)",
        "type": "graph",
        "targets": [
          {
            "expr": "histogram_quantile(0.95, sum(rate(http_request_duration_seconds_bucket[5m])) by (le, service))",
            "legendFormat": "{{ service }} p95"
          }
        ],
        "yAxes": [
          {
            "label": "Seconds",
            "min": 0
          }
        ],
        "gridPos": {
          "h": 8,
          "w": 24,
          "x": 0,
          "y": 8
        }
      }
    ],
    "refresh": "30s",
    "time": {
      "from": "now-1h",
      "to": "now"
    }
  }
}
```

#### **Business Metrics Dashboard**
```json
{
  "dashboard": {
    "title": "LeadSheet E-commerce - Business Metrics",
    "panels": [
      {
        "title": "User Registrations",
        "type": "stat",
        "targets": [
          {
            "expr": "increase(user_registrations_total[1h])",
            "legendFormat": "Registrations/hour"
          }
        ]
      },
      {
        "title": "File Uploads",
        "type": "graph",
        "targets": [
          {
            "expr": "sum(rate(file_uploads_total[5m])) by (purpose)",
            "legendFormat": "{{ purpose }}"
          }
        ]
      },
      {
        "title": "Orders Created",
        "type": "stat",
        "targets": [
          {
            "expr": "increase(orders_created_total[1h])",
            "legendFormat": "Orders/hour"
          }
        ]
      },
      {
        "title": "Revenue (hourly)",
        "type": "graph",
        "targets": [
          {
            "expr": "increase(order_revenue_total[1h])",
            "legendFormat": "Revenue"
          }
        ]
      }
    ]
  }
}
```

## 📝 **Logging**

### **Structured Logging Configuration**

#### **Serilog Configuration**
```csharp
// Program.cs
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.WithProperty("Service", "UserService")
    .Enrich.WithProperty("Version", Assembly.GetExecutingAssembly().GetName().Version?.ToString())
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .Enrich.WithCorrelationId()
    .WriteTo.Console(new JsonFormatter())
    .WriteTo.Loki(
        uri: builder.Configuration["Logging:Loki:Uri"] ?? "http://loki:3100",
        labels: new[]
        {
            new LokiLabel { Key = "service", Value = "userservice" },
            new LokiLabel { Key = "environment", Value = builder.Environment.EnvironmentName.ToLower() }
        })
    .CreateLogger();

builder.Host.UseSerilog();
```

#### **appsettings.json Logging Configuration**
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.EntityFrameworkCore": "Warning",
        "System": "Warning"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "formatter": "Serilog.Formatting.Json.JsonFormatter, Serilog"
        }
      },
      {
        "Name": "Loki",
        "Args": {
          "uri": "LOKI_URI",
          "labels": [
            {
              "key": "service",
              "value": "userservice"
            },
            {
              "key": "environment",
              "value": "production"
            }
          ]
        }
      }
    ],
    "Enrich": [
      "FromLogContext",
      "WithMachineName",
      "WithThreadId"
    ]
  },
  "Logging": {
    "Loki": {
      "Uri": "LOKI_URI"
    }
  }
}
```

### **Correlation ID Middleware**
```csharp
// Shared.Infrastructure/Middleware/CorrelationIdMiddleware.cs
public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private const string CorrelationIdHeader = "X-Correlation-ID";

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = GetOrCreateCorrelationId(context);
        
        // Add to response headers
        context.Response.Headers.Add(CorrelationIdHeader, correlationId);
        
        // Add to log context
        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }

    private static string GetOrCreateCorrelationId(HttpContext context)
    {
        var correlationId = context.Request.Headers[CorrelationIdHeader].FirstOrDefault();
        return string.IsNullOrEmpty(correlationId) ? Guid.NewGuid().ToString() : correlationId;
    }
}
```

### **Structured Logging in Handlers**
```csharp
public class UploadFileHandler : IRequestHandler<UploadFileCommand, FileResponseDto>
{
    private readonly ILogger<UploadFileHandler> _logger;

    public async Task<FileResponseDto> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        using var _ = _logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = request.UserId,
            ["Purpose"] = request.Purpose,
            ["FileName"] = request.File.Name,
            ["FileSize"] = request.File.Size
        });

        _logger.LogInformation("Starting file upload for user {UserId} with purpose {Purpose}",
            request.UserId, request.Purpose);

        try
        {
            var fileId = Guid.NewGuid();
            var objectKey = CreateObjectKey(request, fileId);

            _logger.LogDebug("Generated object key {ObjectKey} for file {FileId}",
                objectKey.Value, fileId);

            // Upload logic...

            _logger.LogInformation("File upload completed successfully. FileId: {FileId}, ObjectKey: {ObjectKey}",
                fileId, objectKey.Value);

            return new FileResponseDto
            {
                FileId = fileId,
                ObjectKey = objectKey.Value,
                FileName = request.File.Name
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File upload failed for user {UserId}",
                request.UserId);
            throw;
        }
    }
}
```

### **Loki Configuration**
```yaml
# k8s/monitoring/loki/deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: loki
  namespace: monitoring
spec:
  replicas: 1
  selector:
    matchLabels:
      app: loki
  template:
    metadata:
      labels:
        app: loki
    spec:
      containers:
      - name: loki
        image: grafana/loki:2.9.0
        ports:
        - containerPort: 3100
        volumeMounts:
        - name: config-volume
          mountPath: /etc/loki
        - name: storage-volume
          mountPath: /loki
        command:
        - /usr/bin/loki
        - -config.file=/etc/loki/loki.yaml
        resources:
          requests:
            memory: "1Gi"
            cpu: "500m"
          limits:
            memory: "2Gi"
            cpu: "1000m"
      volumes:
      - name: config-volume
        configMap:
          name: loki-config
      - name: storage-volume
        persistentVolumeClaim:
          claimName: loki-storage
---
apiVersion: v1
kind: ConfigMap
metadata:
  name: loki-config
  namespace: monitoring
data:
  loki.yaml: |
    auth_enabled: false
    
    server:
      http_listen_port: 3100
    
    ingester:
      lifecycler:
        address: 127.0.0.1
        ring:
          kvstore:
            store: inmemory
          replication_factor: 1
    
    schema_config:
      configs:
        - from: 2020-10-24
          store: boltdb-shipper
          object_store: filesystem
          schema: v11
          index:
            prefix: index_
            period: 24h
    
    storage_config:
      boltdb_shipper:
        active_index_directory: /loki/boltdb-shipper-active
        cache_location: /loki/boltdb-shipper-cache
        shared_store: filesystem
      filesystem:
        directory: /loki/chunks
    
    limits_config:
      enforce_metric_name: false
      reject_old_samples: true
      reject_old_samples_max_age: 168h
    
    chunk_store_config:
      max_look_back_period: 0s
    
    table_manager:
      retention_deletes_enabled: false
      retention_period: 0s
```

## 🔍 **Distributed Tracing**

### **OpenTelemetry Configuration**

#### **Service Configuration**
```csharp
// Program.cs
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddEntityFrameworkCoreInstrumentation()
            .AddSource("UserService")
            .SetSampler(new TraceIdRatioBasedSampler(0.1)) // Sample 10% of traces
            .AddJaegerExporter(options =>
            {
                options.AgentHost = builder.Configuration["Jaeger:AgentHost"];
                options.AgentPort = int.Parse(builder.Configuration["Jaeger:AgentPort"] ?? "6831");
            });
    });

// Create activity source
var activitySource = new ActivitySource("UserService");
builder.Services.AddSingleton(activitySource);
```

#### **Custom Tracing in Handlers**
```csharp
public class LoginUserHandler : IRequestHandler<LoginUserCommand, Result<LoginResponseDto>>
{
    private static readonly ActivitySource ActivitySource = new("UserService");

    public async Task<Result<LoginResponseDto>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        using var activity = ActivitySource.StartActivity("User.Login");
        activity?.SetTag("user.email", request.Email);
        activity?.SetTag("login.source", "web");

        try
        {
            // Authentication logic...
            
            activity?.SetTag("login.success", true);
            activity?.SetTag("user.id", user.Id.ToString());
            
            return Result<LoginResponseDto>.Success(response);
        }
        catch (Exception ex)
        {
            activity?.SetTag("login.success", false);
            activity?.SetTag("error.message", ex.Message);
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
    }
}
```

### **Jaeger Configuration**
```yaml
# k8s/monitoring/jaeger/deployment.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: jaeger
  namespace: monitoring
spec:
  replicas: 1
  selector:
    matchLabels:
      app: jaeger
  template:
    metadata:
      labels:
        app: jaeger
    spec:
      containers:
      - name: jaeger
        image: jaegertracing/all-in-one:1.40
        ports:
        - containerPort: 16686
        - containerPort: 14268
        - containerPort: 6831
          protocol: UDP
        env:
        - name: COLLECTOR_ZIPKIN_HOST_PORT
          value: ":9411"
        - name: SPAN_STORAGE_TYPE
          value: elasticsearch
        - name: ES_SERVER_URLS
          value: http://elasticsearch:9200
        resources:
          requests:
            memory: "512Mi"
            cpu: "250m"
          limits:
            memory: "1Gi"
            cpu: "500m"
```

## 🚨 **Alerting**

### **AlertManager Configuration**
```yaml
# k8s/monitoring/alertmanager/config.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: alertmanager-config
  namespace: monitoring
data:
  alertmanager.yml: |
    global:
      smtp_smarthost: 'smtp.example.com:587'
      smtp_from: 'alerts@leadsheet.com'
    
    route:
      group_by: ['alertname']
      group_wait: 10s
      group_interval: 10s
      repeat_interval: 1h
      receiver: 'web.hook'
      routes:
      - match:
          severity: critical
        receiver: 'critical-alerts'
      - match:
          severity: warning
        receiver: 'warning-alerts'
    
    receivers:
    - name: 'web.hook'
      webhook_configs:
      - url: 'http://webhook-service:5000/alerts'
    
    - name: 'critical-alerts'
      email_configs:
      - to: 'oncall@leadsheet.com'
        subject: 'CRITICAL: {{ .GroupLabels.alertname }}'
        body: |
          {{ range .Alerts }}
          Alert: {{ .Annotations.summary }}
          Description: {{ .Annotations.description }}
          {{ end }}
      slack_configs:
      - api_url: 'YOUR_SLACK_WEBHOOK_URL'
        channel: '#alerts'
        title: 'CRITICAL Alert'
        text: '{{ .CommonAnnotations.summary }}'
    
    - name: 'warning-alerts'
      email_configs:
      - to: 'team@leadsheet.com'
        subject: 'WARNING: {{ .GroupLabels.alertname }}'
    
    inhibit_rules:
    - source_match:
        severity: 'critical'
      target_match:
        severity: 'warning'
      equal: ['alertname', 'instance']
```

### **Alert Rules**
```yaml
# k8s/monitoring/prometheus/alert-rules.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: prometheus-alert-rules
  namespace: monitoring
data:
  leadsheet-alerts.yml: |
    groups:
    - name: leadsheet-system
      rules:
      - alert: ServiceDown
        expr: up == 0
        for: 1m
        labels:
          severity: critical
        annotations:
          summary: "Service {{ $labels.instance }} is down"
          description: "{{ $labels.instance }} has been down for more than 1 minute."
          runbook_url: "https://docs.leadsheet.com/runbooks/service-down"
      
      - alert: HighErrorRate
        expr: (sum(rate(http_requests_total{status_code=~"5.."}[5m])) by (service) / sum(rate(http_requests_total[5m])) by (service)) > 0.1
        for: 5m
        labels:
          severity: critical
        annotations:
          summary: "High error rate on {{ $labels.service }}"
          description: "Error rate is {{ $value | humanizePercentage }} for {{ $labels.service }}"
          runbook_url: "https://docs.leadsheet.com/runbooks/high-error-rate"
      
      - alert: HighLatency
        expr: histogram_quantile(0.95, sum(rate(http_request_duration_seconds_bucket[5m])) by (le, service)) > 2
        for: 10m
        labels:
          severity: warning
        annotations:
          summary: "High latency on {{ $labels.service }}"
          description: "95th percentile latency is {{ $value }}s for {{ $labels.service }}"
      
      - alert: DatabaseConnectionFailure
        expr: increase(database_connection_errors_total[5m]) > 10
        for: 2m
        labels:
          severity: critical
        annotations:
          summary: "Database connection failures"
          description: "{{ $value }} database connection failures in the last 5 minutes"
          runbook_url: "https://docs.leadsheet.com/runbooks/database-issues"
      
      - alert: FileUploadFailures
        expr: increase(file_uploads_total{success="false"}[10m]) > 5
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "Multiple file upload failures"
          description: "{{ $value }} file upload failures in the last 10 minutes"
      
      - alert: MessageQueueBacklog
        expr: rabbitmq_queue_messages > 1000
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "RabbitMQ queue backlog"
          description: "Queue {{ $labels.queue }} has {{ $value }} unprocessed messages"
```

## 📊 **Health Checks**

### **Health Check Implementation**
```csharp
// Shared.Infrastructure/HealthChecks/DatabaseHealthCheck.cs
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly IDbContext _context;

    public DatabaseHealthCheck(IDbContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);
            return HealthCheckResult.Healthy("Database is accessible");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database is not accessible", ex);
        }
    }
}

// Registration in Program.cs
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database")
    .AddCheck("redis", () =>
    {
        // Redis health check logic
        return HealthCheckResult.Healthy();
    })
    .AddCheck("rabbitmq", () =>
    {
        // RabbitMQ health check logic
        return HealthCheckResult.Healthy();
    })
    .AddCheck("external-apis", () =>
    {
        // External API health check
        return HealthCheckResult.Healthy();
    });

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
```

## 🔧 **Deployment Configuration**

### **Monitoring Stack Deployment**
```bash
#!/bin/bash
# devops/scripts/deploy-monitoring.sh

NAMESPACE="monitoring"

echo "Deploying monitoring stack..."

# Create namespace
kubectl create namespace ${NAMESPACE} --dry-run=client -o yaml | kubectl apply -f -

# Deploy Prometheus
kubectl apply -f k8s/monitoring/prometheus/ -n ${NAMESPACE}

# Deploy Grafana
kubectl apply -f k8s/monitoring/grafana/ -n ${NAMESPACE}

# Deploy Loki
kubectl apply -f k8s/monitoring/loki/ -n ${NAMESPACE}

# Deploy Jaeger
kubectl apply -f k8s/monitoring/jaeger/ -n ${NAMESPACE}

# Deploy AlertManager
kubectl apply -f k8s/monitoring/alertmanager/ -n ${NAMESPACE}

echo "Waiting for monitoring services to be ready..."
kubectl wait --for=condition=ready pod -l app=prometheus -n ${NAMESPACE} --timeout=300s
kubectl wait --for=condition=ready pod -l app=grafana -n ${NAMESPACE} --timeout=300s

echo "Monitoring stack deployed successfully!"
echo "Access URLs:"
echo "  Grafana: http://grafana.${NAMESPACE}.svc.cluster.local:3000"
echo "  Prometheus: http://prometheus.${NAMESPACE}.svc.cluster.local:9090"
echo "  Jaeger: http://jaeger.${NAMESPACE}.svc.cluster.local:16686"
```

## 🔗 **Related Documentation**

- [Deployment Guide](Deployment-Guide.md) - Infrastructure deployment
- [Database Management](Database-Management.md) - Database monitoring
- [API Endpoints](../reference/API-Endpoints.md) - Endpoint monitoring
