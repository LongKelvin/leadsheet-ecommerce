# Database Management

Comprehensive database management guide for the LeadSheet E-commerce microservices platform.

## 📋 **Overview**

This document covers database architecture, management procedures, migrations, backups, and operational best practices for PostgreSQL databases across all microservices.

## 🏗️ **Database Architecture**

### **Multi-Database Strategy**
```
┌─────────────────────────────────────────────────────────────┐
│                   PostgreSQL Cluster                       │
├─────────────────────────────────────────────────────────────┤
│  leadsheet_users     │ User accounts, auth, profiles       │
│  leadsheet_files     │ File metadata, storage references   │
│  leadsheet_content   │ Leadsheets, composers, genres       │
│  leadsheet_payments  │ Payments, billing, subscriptions    │
│  leadsheet_orders    │ Orders, delivery, purchase history  │
│  leadsheet_events    │ Event store, integration events     │
└─────────────────────────────────────────────────────────────┘
```

### **Connection String Pattern**
Following the coding instructions double-indirection pattern:

```json
// appsettings.json (Keys)
{
  "Database": {
    "Host": "POSTGRES_HOST",
    "Port": "POSTGRES_PORT", 
    "Database": "POSTGRES_DB",
    "Username": "POSTGRES_USER",
    "Password": "POSTGRES_PASSWORD"
  }
}
```

```bash
# .env (Values)
POSTGRES_HOST=localhost
POSTGRES_PORT=5432
POSTGRES_DB=leadsheet_users
POSTGRES_USER=leadsheet_app
POSTGRES_PASSWORD=secure_password
```

```csharp
// Connection string builder
public static class PostgresConnectionStringBuilder
{
    public static string BuildPostgresConnection(IConfiguration config, string serviceName)
    {
        var host = config[config["Database:Host"]];
        var port = config[config["Database:Port"]];
        var database = config[config["Database:Database"]];
        var username = config[config["Database:Username"]];
        var password = config[config["Database:Password"]];

        return $"Host={host};Port={port};Database={database};Username={username};Password={password};";
    }
}
```

## 🗃️ **Database Per Service**

### **UserService Database Schema**
```sql
-- leadsheet_users database
CREATE DATABASE leadsheet_users;

-- Users table
CREATE TABLE users (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    email VARCHAR(255) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100) NOT NULL,
    bio TEXT,
    website VARCHAR(255),
    avatar_file_id UUID,
    avatar_url VARCHAR(500),
    email_confirmed BOOLEAN DEFAULT FALSE,
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    version INTEGER DEFAULT 1
);

-- User roles
CREATE TABLE user_roles (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    role_name VARCHAR(50) NOT NULL,
    assigned_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    assigned_by UUID REFERENCES users(id)
);

-- User sessions
CREATE TABLE user_sessions (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    refresh_token VARCHAR(500) NOT NULL,
    device_info VARCHAR(255),
    ip_address INET,
    expires_at TIMESTAMP WITH TIME ZONE NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    is_revoked BOOLEAN DEFAULT FALSE
);

-- Indexes
CREATE INDEX idx_users_email ON users(email);
CREATE INDEX idx_users_active ON users(is_active);
CREATE INDEX idx_user_roles_user_id ON user_roles(user_id);
CREATE INDEX idx_user_sessions_user_id ON user_sessions(user_id);
CREATE INDEX idx_user_sessions_refresh_token ON user_sessions(refresh_token);
```

### **FileStorageService Database Schema**
```sql
-- leadsheet_files database
CREATE DATABASE leadsheet_files;

-- File metadata
CREATE TABLE stored_files (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    object_key VARCHAR(500) UNIQUE NOT NULL,
    file_name VARCHAR(255) NOT NULL,
    content_type VARCHAR(100) NOT NULL,
    file_size BIGINT NOT NULL,
    uploaded_by UUID NOT NULL,
    entity_type VARCHAR(50) NOT NULL,
    entity_id UUID NOT NULL,
    purpose VARCHAR(50) NOT NULL,
    is_temporary BOOLEAN DEFAULT FALSE,
    expires_at TIMESTAMP WITH TIME ZONE,
    is_replaced BOOLEAN DEFAULT FALSE,
    replaced_by UUID REFERENCES stored_files(id),
    upload_completed BOOLEAN DEFAULT FALSE,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    version INTEGER DEFAULT 1
);

-- File processing records
CREATE TABLE file_processing (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    file_id UUID NOT NULL REFERENCES stored_files(id) ON DELETE CASCADE,
    processing_type VARCHAR(50) NOT NULL, -- 'thumbnail', 'watermark', 'compression'
    status VARCHAR(20) NOT NULL DEFAULT 'pending', -- 'pending', 'processing', 'completed', 'failed'
    started_at TIMESTAMP WITH TIME ZONE,
    completed_at TIMESTAMP WITH TIME ZONE,
    error_message TEXT,
    processing_results JSONB,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Indexes
CREATE INDEX idx_stored_files_object_key ON stored_files(object_key);
CREATE INDEX idx_stored_files_entity ON stored_files(entity_type, entity_id);
CREATE INDEX idx_stored_files_purpose ON stored_files(purpose);
CREATE INDEX idx_stored_files_uploaded_by ON stored_files(uploaded_by);
CREATE INDEX idx_stored_files_expires_at ON stored_files(expires_at) WHERE expires_at IS NOT NULL;
CREATE INDEX idx_file_processing_file_id ON file_processing(file_id);
CREATE INDEX idx_file_processing_status ON file_processing(status);
```

### **LeadService Database Schema**
```sql
-- leadsheet_content database
CREATE DATABASE leadsheet_content;

-- Lead sheets
CREATE TABLE lead_sheets (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    title VARCHAR(255) NOT NULL,
    composer VARCHAR(255) NOT NULL,
    arranger VARCHAR(255),
    genre VARCHAR(100) NOT NULL,
    key_signature VARCHAR(20) NOT NULL,
    tempo INTEGER,
    time_signature VARCHAR(10),
    difficulty VARCHAR(20) NOT NULL,
    description TEXT,
    price DECIMAL(10,2) NOT NULL,
    duration_seconds INTEGER,
    created_by UUID NOT NULL,
    is_published BOOLEAN DEFAULT FALSE,
    published_at TIMESTAMP WITH TIME ZONE,
    main_file_id UUID,
    main_file_object_key VARCHAR(500),
    audio_preview_file_id UUID,
    audio_preview_url VARCHAR(500),
    thumbnail_file_id UUID,
    thumbnail_url VARCHAR(500),
    download_count INTEGER DEFAULT 0,
    rating_average DECIMAL(3,2) DEFAULT 0.0,
    rating_count INTEGER DEFAULT 0,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    version INTEGER DEFAULT 1
);

-- Lead sheet tags
CREATE TABLE lead_sheet_tags (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    lead_sheet_id UUID NOT NULL REFERENCES lead_sheets(id) ON DELETE CASCADE,
    tag_name VARCHAR(50) NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- User ratings
CREATE TABLE lead_sheet_ratings (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    lead_sheet_id UUID NOT NULL REFERENCES lead_sheets(id) ON DELETE CASCADE,
    user_id UUID NOT NULL,
    rating INTEGER NOT NULL CHECK (rating >= 1 AND rating <= 5),
    review TEXT,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    UNIQUE(lead_sheet_id, user_id)
);

-- Indexes
CREATE INDEX idx_lead_sheets_composer ON lead_sheets(composer);
CREATE INDEX idx_lead_sheets_genre ON lead_sheets(genre);
CREATE INDEX idx_lead_sheets_published ON lead_sheets(is_published);
CREATE INDEX idx_lead_sheets_created_by ON lead_sheets(created_by);
CREATE INDEX idx_lead_sheet_tags_name ON lead_sheet_tags(tag_name);
CREATE INDEX idx_lead_sheet_ratings_sheet_id ON lead_sheet_ratings(lead_sheet_id);
CREATE INDEX idx_lead_sheet_ratings_user_id ON lead_sheet_ratings(user_id);
```

### **PaymentService Database Schema**
```sql
-- leadsheet_payments database
CREATE DATABASE leadsheet_payments;

-- Payment intents
CREATE TABLE payment_intents (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    stripe_payment_intent_id VARCHAR(255) UNIQUE NOT NULL,
    user_id UUID NOT NULL,
    amount_cents INTEGER NOT NULL,
    currency VARCHAR(3) NOT NULL DEFAULT 'USD',
    status VARCHAR(50) NOT NULL,
    description TEXT,
    metadata JSONB,
    client_secret VARCHAR(500),
    payment_method_id VARCHAR(255),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Payment items
CREATE TABLE payment_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    payment_intent_id UUID NOT NULL REFERENCES payment_intents(id) ON DELETE CASCADE,
    leadsheet_id UUID NOT NULL,
    leadsheet_title VARCHAR(255) NOT NULL,
    quantity INTEGER NOT NULL DEFAULT 1,
    unit_price_cents INTEGER NOT NULL,
    total_price_cents INTEGER NOT NULL,
    license_type VARCHAR(50) NOT NULL DEFAULT 'personal'
);

-- Products
CREATE TABLE products (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    stripe_product_id VARCHAR(255) UNIQUE,
    name VARCHAR(255) NOT NULL,
    description TEXT,
    price_cents INTEGER NOT NULL,
    currency VARCHAR(3) NOT NULL DEFAULT 'USD',
    category VARCHAR(100) NOT NULL,
    leadsheet_id UUID,
    is_active BOOLEAN DEFAULT TRUE,
    metadata JSONB,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW()
);

-- Indexes
CREATE INDEX idx_payment_intents_user_id ON payment_intents(user_id);
CREATE INDEX idx_payment_intents_status ON payment_intents(status);
CREATE INDEX idx_payment_items_payment_intent_id ON payment_items(payment_intent_id);
CREATE INDEX idx_payment_items_leadsheet_id ON payment_items(leadsheet_id);
CREATE INDEX idx_products_leadsheet_id ON products(leadsheet_id);
CREATE INDEX idx_products_category ON products(category);
```

### **OrderService Database Schema**
```sql
-- leadsheet_orders database
CREATE DATABASE leadsheet_orders;

-- Orders
CREATE TABLE orders (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_number VARCHAR(50) UNIQUE NOT NULL,
    user_id UUID NOT NULL,
    total_amount_cents INTEGER NOT NULL,
    currency VARCHAR(3) NOT NULL DEFAULT 'USD',
    status VARCHAR(50) NOT NULL DEFAULT 'pending',
    payment_intent_id VARCHAR(255),
    billing_email VARCHAR(255) NOT NULL,
    billing_name VARCHAR(255) NOT NULL,
    notes TEXT,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    completed_at TIMESTAMP WITH TIME ZONE,
    version INTEGER DEFAULT 1
);

-- Order items
CREATE TABLE order_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id UUID NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
    leadsheet_id UUID NOT NULL,
    leadsheet_title VARCHAR(255) NOT NULL,
    composer VARCHAR(255) NOT NULL,
    quantity INTEGER NOT NULL DEFAULT 1,
    unit_price_cents INTEGER NOT NULL,
    total_price_cents INTEGER NOT NULL,
    license_type VARCHAR(50) NOT NULL DEFAULT 'personal',
    status VARCHAR(50) NOT NULL DEFAULT 'pending'
);

-- Delivery files
CREATE TABLE delivery_files (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id UUID NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
    leadsheet_id UUID NOT NULL,
    file_id UUID NOT NULL,
    object_key VARCHAR(500) NOT NULL,
    download_url VARCHAR(500),
    file_size_bytes BIGINT,
    content_type VARCHAR(100),
    created_at TIMESTAMP WITH TIME ZONE DEFAULT NOW(),
    expires_at TIMESTAMP WITH TIME ZONE,
    download_count INTEGER DEFAULT 0,
    last_downloaded_at TIMESTAMP WITH TIME ZONE
);

-- Indexes
CREATE INDEX idx_orders_user_id ON orders(user_id);
CREATE INDEX idx_orders_status ON orders(status);
CREATE INDEX idx_orders_order_number ON orders(order_number);
CREATE INDEX idx_order_items_order_id ON order_items(order_id);
CREATE INDEX idx_order_items_leadsheet_id ON order_items(leadsheet_id);
CREATE INDEX idx_delivery_files_order_id ON delivery_files(order_id);
CREATE INDEX idx_delivery_files_expires_at ON delivery_files(expires_at) WHERE expires_at IS NOT NULL;
```

## 🔧 **Entity Framework Configuration**

### **DbContext Implementation**
```csharp
// UserService.Infrastructure/Data/UserDbContext.cs
public class UserDbContext : DbContext
{
    public UserDbContext(DbContextOptions<UserDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }
    public DbSet<UserSession> UserSessions { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Id)
                .HasColumnName("id")
                .ValueGeneratedNever(); // We generate GUIDs in domain
            
            entity.Property(e => e.Email)
                .HasColumnName("email")
                .HasMaxLength(255)
                .IsRequired();
            
            entity.Property(e => e.PasswordHash)
                .HasColumnName("password_hash")
                .HasMaxLength(255)
                .IsRequired();
            
            entity.Property(e => e.FirstName)
                .HasColumnName("first_name")
                .HasMaxLength(100)
                .IsRequired();
            
            entity.Property(e => e.LastName)
                .HasColumnName("last_name")
                .HasMaxLength(100)
                .IsRequired();
            
            entity.Property(e => e.Bio)
                .HasColumnName("bio");
            
            entity.Property(e => e.Website)
                .HasColumnName("website")
                .HasMaxLength(255);
            
            entity.Property(e => e.AvatarFileId)
                .HasColumnName("avatar_file_id");
            
            entity.Property(e => e.AvatarUrl)
                .HasColumnName("avatar_url")
                .HasMaxLength(500);
            
            entity.Property(e => e.EmailConfirmed)
                .HasColumnName("email_confirmed")
                .HasDefaultValue(false);
            
            entity.Property(e => e.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(true);
            
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("NOW()");
            
            entity.Property(e => e.UpdatedAt)
                .HasColumnName("updated_at")
                .HasDefaultValueSql("NOW()");
            
            entity.Property(e => e.Version)
                .HasColumnName("version")
                .IsConcurrencyToken();

            // Indexes
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.IsActive);
        });

        // User roles configuration
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("user_roles");
            entity.HasKey(e => e.Id);
            
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasIndex(e => e.UserId);
        });

        // User sessions configuration
        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.ToTable("user_sessions");
            entity.HasKey(e => e.Id);
            
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.RefreshToken);
        });
    }
}
```

### **Database Context Registration**
```csharp
// UserService.Infrastructure/DependencyInjection.cs
public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
{
    // Database registration
    var connectionString = PostgresConnectionStringBuilder.BuildPostgresConnection(configuration, "UserService");
    
    services.AddDbContext<UserDbContext>(options =>
    {
        options.UseNpgsql(connectionString, npgsqlOptions =>
        {
            npgsqlOptions.MigrationsAssembly(typeof(UserDbContext).Assembly.FullName);
            npgsqlOptions.CommandTimeout(30);
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorCodesToAdd: null);
        });
        
        // Enable sensitive data logging in development only
        if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development")
        {
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
        }
    });

    // Health checks
    services.AddHealthChecks()
        .AddNpgSql(connectionString, name: "database");

    return services;
}
```

## 📦 **Migrations Management**

### **Migration Commands**
```bash
# Create new migration
dotnet ef migrations add InitialCreate -p UserService.Infrastructure -s UserService.Api

# Update database
dotnet ef database update -p UserService.Infrastructure -s UserService.Api

# Generate SQL script
dotnet ef migrations script -p UserService.Infrastructure -s UserService.Api -o migrations.sql

# Remove last migration (if not applied)
dotnet ef migrations remove -p UserService.Infrastructure -s UserService.Api

# List migrations
dotnet ef migrations list -p UserService.Infrastructure -s UserService.Api
```

### **Migration Automation Script**
```bash
#!/bin/bash
# devops/scripts/migrate-databases.sh

set -euo pipefail

ENVIRONMENT=${1:-development}
SERVICE=${2:-all}

echo "Running database migrations for ${ENVIRONMENT} environment..."

SERVICES=("UserService" "FileStorageService" "LeadService" "PaymentService" "OrderService")

migrate_service() {
    local service=$1
    echo "Migrating ${service}..."
    
    cd "src/backend/${service}"
    
    # Build the project first
    dotnet build "${service}.Api/${service}.Api.csproj" --no-restore
    
    # Run migrations
    dotnet ef database update \
        --project "${service}.Infrastructure/${service}.Infrastructure.csproj" \
        --startup-project "${service}.Api/${service}.Api.csproj" \
        --verbose
    
    echo "✅ ${service} migration completed"
    cd - > /dev/null
}

if [ "$SERVICE" = "all" ]; then
    for service in "${SERVICES[@]}"; do
        migrate_service "$service"
    done
else
    migrate_service "$SERVICE"
fi

echo "🎉 Database migrations completed successfully!"
```

### **Docker Migration Script**
```bash
#!/bin/bash
# devops/scripts/migrate-docker.sh

set -euo pipefail

ENVIRONMENT=${1:-development}
NAMESPACE="leadsheet-${ENVIRONMENT}"

echo "Running database migrations in Docker environment..."

SERVICES=("userservice" "filestorage" "leadservice" "paymentservice" "orderservice")

for service in "${SERVICES[@]}"; do
    echo "Migrating ${service}..."
    
    # Find running pod
    POD_NAME=$(kubectl get pods -l app=${service} -n ${NAMESPACE} -o jsonpath='{.items[0].metadata.name}')
    
    if [ -z "$POD_NAME" ]; then
        echo "❌ No running pod found for ${service}"
        continue
    fi
    
    # Run migration
    kubectl exec ${POD_NAME} -n ${NAMESPACE} -- \
        dotnet ef database update --verbose
    
    echo "✅ ${service} migration completed"
done

echo "🎉 Docker database migrations completed!"
```

## 💾 **Backup and Recovery**

### **Automated Backup Script**
```bash
#!/bin/bash
# devops/scripts/backup-databases.sh

set -euo pipefail

ENVIRONMENT=${1:-production}
BACKUP_RETENTION_DAYS=${2:-30}
TIMESTAMP=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR="/backups/${ENVIRONMENT}/${TIMESTAMP}"

echo "Creating database backups for ${ENVIRONMENT} environment..."

# Create backup directory
mkdir -p ${BACKUP_DIR}

# Database list
DATABASES=(
    "leadsheet_users"
    "leadsheet_files" 
    "leadsheet_content"
    "leadsheet_payments"
    "leadsheet_orders"
)

# Backup function
backup_database() {
    local db_name=$1
    local backup_file="${BACKUP_DIR}/${db_name}_${TIMESTAMP}.sql"
    
    echo "Backing up ${db_name}..."
    
    if [ "$ENVIRONMENT" = "production" ]; then
        # Production - use kubectl to access pod
        kubectl exec deployment/postgres -n leadsheet-prod -- \
            pg_dump -U ${POSTGRES_USER} -d ${db_name} \
            --no-owner --no-privileges --clean --if-exists \
            > ${backup_file}
    else
        # Development - direct connection
        pg_dump -h ${POSTGRES_HOST} -p ${POSTGRES_PORT} -U ${POSTGRES_USER} -d ${db_name} \
            --no-owner --no-privileges --clean --if-exists \
            > ${backup_file}
    fi
    
    # Compress backup
    gzip ${backup_file}
    
    echo "✅ ${db_name} backup completed: ${backup_file}.gz"
}

# Create backups
for db in "${DATABASES[@]}"; do
    backup_database "$db"
done

# Create metadata file
cat > ${BACKUP_DIR}/backup_metadata.json << EOF
{
    "timestamp": "${TIMESTAMP}",
    "environment": "${ENVIRONMENT}",
    "backup_type": "full",
    "databases": $(printf '%s\n' "${DATABASES[@]}" | jq -R . | jq -s .),
    "created_by": "$(whoami)",
    "hostname": "$(hostname)",
    "pg_version": "$(psql --version | head -1)"
}
EOF

# Create combined archive
cd /backups/${ENVIRONMENT}
tar -czf "complete_backup_${TIMESTAMP}.tar.gz" "${TIMESTAMP}/"

# Cleanup old backups
find /backups/${ENVIRONMENT} -name "complete_backup_*.tar.gz" -mtime +${BACKUP_RETENTION_DAYS} -delete
find /backups/${ENVIRONMENT} -maxdepth 1 -type d -mtime +${BACKUP_RETENTION_DAYS} -exec rm -rf {} \;

echo "🎉 Backup completed: complete_backup_${TIMESTAMP}.tar.gz"
echo "📊 Backup statistics:"
echo "  Size: $(du -h complete_backup_${TIMESTAMP}.tar.gz | cut -f1)"
echo "  Databases: ${#DATABASES[@]}"
echo "  Retention: ${BACKUP_RETENTION_DAYS} days"
```

### **Database Restore Script**
```bash
#!/bin/bash
# devops/scripts/restore-database.sh

set -euo pipefail

BACKUP_FILE=${1}
TARGET_ENVIRONMENT=${2:-staging}
SPECIFIC_DATABASE=${3:-all}

if [ ! -f "${BACKUP_FILE}" ]; then
    echo "❌ Backup file not found: ${BACKUP_FILE}"
    exit 1
fi

echo "Restoring database from backup: ${BACKUP_FILE}"
echo "Target environment: ${TARGET_ENVIRONMENT}"

# Extract backup if it's compressed
if [[ ${BACKUP_FILE} == *.tar.gz ]]; then
    EXTRACT_DIR="/tmp/restore_$(date +%s)"
    mkdir -p ${EXTRACT_DIR}
    tar -xzf ${BACKUP_FILE} -C ${EXTRACT_DIR}
    BACKUP_DIR=$(find ${EXTRACT_DIR} -maxdepth 1 -type d | tail -1)
else
    BACKUP_DIR=$(dirname ${BACKUP_FILE})
fi

# Restore function
restore_database() {
    local db_name=$1
    local sql_file="${BACKUP_DIR}/${db_name}_*.sql.gz"
    
    # Find the SQL file (handle wildcards)
    sql_file=$(ls ${sql_file} 2>/dev/null | head -1)
    
    if [ ! -f "${sql_file}" ]; then
        echo "⚠️  Backup file not found for ${db_name}, skipping..."
        return
    fi
    
    echo "Restoring ${db_name} from ${sql_file}..."
    
    # Create database if it doesn't exist
    if [ "$TARGET_ENVIRONMENT" = "staging" ]; then
        kubectl exec deployment/postgres -n leadsheet-staging -- \
            psql -U ${POSTGRES_USER} -c "CREATE DATABASE ${db_name};" || true
    else
        createdb -h ${POSTGRES_HOST} -p ${POSTGRES_PORT} -U ${POSTGRES_USER} ${db_name} || true
    fi
    
    # Restore data
    if [ "$TARGET_ENVIRONMENT" = "staging" ]; then
        zcat ${sql_file} | kubectl exec -i deployment/postgres -n leadsheet-staging -- \
            psql -U ${POSTGRES_USER} -d ${db_name}
    else
        zcat ${sql_file} | psql -h ${POSTGRES_HOST} -p ${POSTGRES_PORT} -U ${POSTGRES_USER} -d ${db_name}
    fi
    
    echo "✅ ${db_name} restore completed"
}

# Restore databases
DATABASES=(
    "leadsheet_users"
    "leadsheet_files" 
    "leadsheet_content"
    "leadsheet_payments"
    "leadsheet_orders"
)

if [ "$SPECIFIC_DATABASE" = "all" ]; then
    for db in "${DATABASES[@]}"; do
        restore_database "$db"
    done
else
    restore_database "$SPECIFIC_DATABASE"
fi

# Cleanup temporary files
if [[ ${BACKUP_FILE} == *.tar.gz ]]; then
    rm -rf ${EXTRACT_DIR}
fi

echo "🎉 Database restore completed!"
```

## 📊 **Database Monitoring**

### **Performance Monitoring Queries**
```sql
-- Check database connections
SELECT 
    datname,
    numbackends,
    xact_commit,
    xact_rollback,
    blks_read,
    blks_hit,
    tup_returned,
    tup_fetched,
    tup_inserted,
    tup_updated,
    tup_deleted
FROM pg_stat_database 
WHERE datname LIKE 'leadsheet_%';

-- Check table sizes
SELECT 
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) as size,
    pg_total_relation_size(schemaname||'.'||tablename) as size_bytes
FROM pg_tables 
WHERE schemaname = 'public'
ORDER BY size_bytes DESC;

-- Check slow queries
SELECT 
    query,
    calls,
    total_time,
    mean_time,
    rows
FROM pg_stat_statements 
ORDER BY mean_time DESC 
LIMIT 10;

-- Check index usage
SELECT 
    schemaname,
    tablename,
    indexname,
    idx_scan,
    idx_tup_read,
    idx_tup_fetch
FROM pg_stat_user_indexes
ORDER BY idx_scan DESC;

-- Check locks
SELECT 
    l.pid,
    l.mode,
    l.locktype,
    l.relation::regclass,
    l.transactionid,
    l.granted,
    a.query
FROM pg_locks l
JOIN pg_stat_activity a ON l.pid = a.pid
WHERE l.granted = false;
```

### **Prometheus Exporter Configuration**
```yaml
# k8s/monitoring/postgres-exporter.yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: postgres-exporter
  namespace: monitoring
spec:
  replicas: 1
  selector:
    matchLabels:
      app: postgres-exporter
  template:
    metadata:
      labels:
        app: postgres-exporter
    spec:
      containers:
      - name: postgres-exporter
        image: prometheuscommunity/postgres-exporter:v0.11.1
        ports:
        - containerPort: 9187
        env:
        - name: DATA_SOURCE_NAME
          valueFrom:
            secretKeyRef:
              name: postgres-exporter-secret
              key: data-source-name
        resources:
          requests:
            memory: "128Mi"
            cpu: "100m"
          limits:
            memory: "256Mi"
            cpu: "200m"
---
apiVersion: v1
kind: Secret
metadata:
  name: postgres-exporter-secret
  namespace: monitoring
type: Opaque
stringData:
  data-source-name: "postgresql://monitoring_user:password@postgres:5432/postgres?sslmode=disable"
```

## 🔧 **Database Maintenance**

### **Vacuum and Analyze Automation**
```sql
-- Create maintenance function
CREATE OR REPLACE FUNCTION perform_maintenance()
RETURNS void AS $$
DECLARE
    table_record RECORD;
BEGIN
    -- Auto vacuum and analyze all tables
    FOR table_record IN 
        SELECT schemaname, tablename 
        FROM pg_tables 
        WHERE schemaname = 'public'
    LOOP
        EXECUTE format('VACUUM ANALYZE %I.%I', table_record.schemaname, table_record.tablename);
        RAISE NOTICE 'Vacuumed and analyzed %.%', table_record.schemaname, table_record.tablename;
    END LOOP;
END;
$$ LANGUAGE plpgsql;

-- Schedule maintenance (use pg_cron extension)
SELECT cron.schedule('database-maintenance', '0 2 * * 0', 'SELECT perform_maintenance();');
```

### **Database Health Check Script**
```bash
#!/bin/bash
# devops/scripts/database-health-check.sh

set -euo pipefail

ENVIRONMENT=${1:-production}

echo "Running database health checks for ${ENVIRONMENT}..."

# Health check function
check_database_health() {
    local db_name=$1
    
    echo "Checking ${db_name}..."
    
    # Connection test
    if [ "$ENVIRONMENT" = "production" ]; then
        kubectl exec deployment/postgres -n leadsheet-prod -- \
            psql -U ${POSTGRES_USER} -d ${db_name} -c "SELECT 1;" > /dev/null
    else
        psql -h ${POSTGRES_HOST} -p ${POSTGRES_PORT} -U ${POSTGRES_USER} -d ${db_name} -c "SELECT 1;" > /dev/null
    fi
    
    if [ $? -eq 0 ]; then
        echo "✅ ${db_name} connection: OK"
    else
        echo "❌ ${db_name} connection: FAILED"
        return 1
    fi
    
    # Check table counts
    local table_count
    if [ "$ENVIRONMENT" = "production" ]; then
        table_count=$(kubectl exec deployment/postgres -n leadsheet-prod -- \
            psql -U ${POSTGRES_USER} -d ${db_name} -t -c "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'public';")
    else
        table_count=$(psql -h ${POSTGRES_HOST} -p ${POSTGRES_PORT} -U ${POSTGRES_USER} -d ${db_name} -t -c "SELECT COUNT(*) FROM information_schema.tables WHERE table_schema = 'public';")
    fi
    
    echo "📊 ${db_name} tables: ${table_count// /}"
}

# Check all databases
DATABASES=(
    "leadsheet_users"
    "leadsheet_files" 
    "leadsheet_content"
    "leadsheet_payments"
    "leadsheet_orders"
)

for db in "${DATABASES[@]}"; do
    check_database_health "$db"
done

echo "🎉 Database health check completed!"
```

## 🔒 **Security Best Practices**

### **Database User Management**
```sql
-- Create application user with limited privileges
CREATE USER leadsheet_app WITH PASSWORD 'secure_random_password';

-- Grant necessary permissions only
GRANT CONNECT ON DATABASE leadsheet_users TO leadsheet_app;
GRANT USAGE ON SCHEMA public TO leadsheet_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO leadsheet_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO leadsheet_app;

-- Create read-only user for reporting
CREATE USER leadsheet_readonly WITH PASSWORD 'secure_readonly_password';
GRANT CONNECT ON DATABASE leadsheet_users TO leadsheet_readonly;
GRANT USAGE ON SCHEMA public TO leadsheet_readonly;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO leadsheet_readonly;

-- Create monitoring user
CREATE USER monitoring_user WITH PASSWORD 'monitoring_password';
GRANT CONNECT ON DATABASE postgres TO monitoring_user;
GRANT SELECT ON pg_stat_database, pg_stat_user_tables, pg_stat_statements TO monitoring_user;
```

### **Row Level Security (RLS)**
```sql
-- Enable RLS on sensitive tables
ALTER TABLE users ENABLE ROW LEVEL SECURITY;

-- Create policy for users to only see their own data
CREATE POLICY user_self_access ON users
    FOR ALL
    TO leadsheet_app
    USING (id = current_setting('app.current_user_id')::UUID);

-- Allow admins to see all users
CREATE POLICY admin_access ON users
    FOR ALL
    TO leadsheet_app
    USING (
        EXISTS (
            SELECT 1 FROM user_roles ur 
            WHERE ur.user_id = current_setting('app.current_user_id')::UUID 
            AND ur.role_name = 'admin'
        )
    );
```

## 🔗 **Related Documentation**

- [Deployment Guide](Deployment-Guide.md) - Database deployment
- [Monitoring and Logging](Monitoring-Logging.md) - Database monitoring
- [Constants and Configuration](../reference/Constants-and-Configuration.md) - Database configuration
