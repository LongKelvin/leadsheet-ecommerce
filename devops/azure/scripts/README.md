# LeadSheet E-Commerce - Azure Deployment Scripts

Reusable, parameterized PowerShell scripts for deploying and managing the LeadSheet E-Commerce platform on Azure Container Apps.

## Directory Structure

```
devops/azure/scripts/
├── auth/                    # Authentication & subscription
│   └── login-and-subscription.ps1
├── foundation/              # Core infrastructure
│   ├── create-resource-group.ps1
│   └── create-log-analytics.ps1
├── registry/                # Container Registry
│   ├── create-acr.ps1
│   └── acr-login.ps1
├── build/                   # Docker image building
│   └── build-and-push-image.ps1
├── deploy/                  # Container deployment
│   ├── create-container-app-env.ps1
│   ├── deploy-container.ps1
│   └── update-container-image.ps1
├── config/                  # Configuration management
│   ├── set-env-vars.ps1
│   ├── create-keyvault.ps1
│   ├── set-secrets.ps1
│   └── managed-identity-setup.ps1
├── monitoring/              # Logs & health checks
│   ├── logs-and-monitoring.ps1
│   └── health-check.ps1
├── ops/                     # Operations & maintenance
│   ├── restart-container.ps1
│   ├── scale-container.ps1
│   ├── cleanup-resources.ps1
│   ├── delete-resource-group.ps1
│   └── cost-estimation.ps1
├── deploy-all.ps1          # Master orchestration script
└── README.md               # This file
```

## Quick Start

### Prerequisites

1. **Azure CLI** - Install from https://docs.microsoft.com/en-us/cli/azure/install-azure-cli
2. **Docker Desktop** - Required for building images
3. **Azure Subscription** - With sufficient permissions

### Full Deployment

Deploy everything to a new environment:

```powershell
# Login to Azure
.\auth\login-and-subscription.ps1 -SubscriptionId "your-subscription-id"

# Deploy all services to dev environment
.\deploy-all.ps1 -Environment "dev"
```

### Individual Steps

For more control, run individual scripts:

```powershell
# 1. Create resource group
.\foundation\create-resource-group.ps1 `
    -ResourceGroupName "rg-leadsheet-dev" `
    -Location "japaneast" `
    -Environment "dev"

# 2. Create Container Registry
.\registry\create-acr.ps1 `
    -AcrName "acrleadsheetdevjd" `
    -ResourceGroupName "rg-leadsheet-dev"

# 3. Build and push an image
.\build\build-and-push-image.ps1 `
    -ImageName "user-service" `
    -AcrName "acrleadsheetdevjd" `
    -DockerfilePath "src/backend/UserService/UserService.Api/Dockerfile"

# 4. Deploy the container
.\deploy\deploy-container.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -EnvironmentName "leadsheet-dev-env" `
    -Image "acrleadsheetdevjd.azurecr.io/user-service:latest"
```

## Script Reference

### Authentication

#### login-and-subscription.ps1
```powershell
.\auth\login-and-subscription.ps1 `
    -SubscriptionId "xxxx-xxxx-xxxx" `  # Optional: specific subscription
    -UseDeviceCode                        # Optional: device code flow for SSH
```

### Foundation

#### create-resource-group.ps1
```powershell
.\foundation\create-resource-group.ps1 `
    -ResourceGroupName "rg-leadsheet-dev" `
    -Location "japaneast" `
    -Environment "dev" `                  # Optional: adds tags
    -Project "leadsheet"                  # Optional: project tag
```

#### create-log-analytics.ps1
```powershell
.\foundation\create-log-analytics.ps1 `
    -WorkspaceName "log-leadsheet-dev" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -RetentionDays 30                     # Optional: default 30
```

### Registry

#### create-acr.ps1
```powershell
.\registry\create-acr.ps1 `
    -AcrName "acrleadsheetdevjd" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -Sku "Basic"                          # Optional: Basic, Standard, Premium
```

#### acr-login.ps1
```powershell
.\registry\acr-login.ps1 -AcrName "acrleadsheetdevjd"
```

### Build

#### build-and-push-image.ps1
```powershell
.\build\build-and-push-image.ps1 `
    -ImageName "user-service" `
    -AcrName "acrleadsheetdevjd" `
    -DockerfilePath "src/backend/UserService/UserService.Api/Dockerfile" `
    -ContextPath "src/backend" `          # Optional: build context
    -TagWithGitSha                        # Optional: add git SHA tag
    -NoCache                              # Optional: fresh build
```

### Deploy

#### create-container-app-env.ps1
```powershell
.\deploy\create-container-app-env.ps1 `
    -EnvironmentName "leadsheet-dev-env" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -LogAnalyticsWorkspace "log-leadsheet-dev"
```

#### deploy-container.ps1
```powershell
.\deploy\deploy-container.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -EnvironmentName "leadsheet-dev-env" `
    -Image "acrleadsheetdevjd.azurecr.io/user-service:latest" `
    -Cpu "0.25" `                         # Optional: vCPU cores
    -Memory "0.5Gi" `                     # Optional: memory
    -TargetPort 5001 `                    # Optional: container port
    -MinReplicas 0 `                      # Optional: scale-to-zero
    -MaxReplicas 5 `                      # Optional: max scale
    -IsExternal                           # Optional: external ingress
```

#### update-container-image.ps1
```powershell
.\deploy\update-container-image.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -NewImage "acrleadsheetdevjd.azurecr.io/user-service:v2.0.0"
```

### Configuration

#### set-env-vars.ps1
```powershell
.\config\set-env-vars.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -EnvVars @{
        "ASPNETCORE_ENVIRONMENT" = "Development"
        "ConnectionStrings__Redis" = "redis:6380,ssl=true"
    }
```

#### create-keyvault.ps1
```powershell
.\config\create-keyvault.ps1 `
    -KeyVaultName "kv-leadsheet-dev" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -EnableSoftDelete $false              # Optional: disable for dev
```

#### set-secrets.ps1
```powershell
.\config\set-secrets.ps1 `
    -KeyVaultName "kv-leadsheet-dev" `
    -SecretName "DbPassword" `
    -SecretValue "super-secret"
```

#### managed-identity-setup.ps1
```powershell
.\config\managed-identity-setup.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -AcrName "acrleadsheetdevjd" `
    -KeyVaultName "kv-leadsheet-dev"
```

### Monitoring

#### logs-and-monitoring.ps1
```powershell
.\monitoring\logs-and-monitoring.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -Tail 100 `                           # Optional: number of lines
    -Follow                               # Optional: stream logs
```

#### health-check.ps1
```powershell
.\monitoring\health-check.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -HealthPath "/health" `               # Optional: health endpoint
    -RetryCount 3                         # Optional: retry attempts
```

### Operations

#### restart-container.ps1
```powershell
.\ops\restart-container.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -WaitForReady $true                   # Optional: wait for healthy
```

#### scale-container.ps1
```powershell
.\ops\scale-container.ps1 `
    -AppName "user-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -MinReplicas 2 `
    -MaxReplicas 10
```

#### cleanup-resources.ps1
```powershell
.\ops\cleanup-resources.ps1 `
    -AppName "test-service" `
    -ResourceGroupName "rg-leadsheet-dev" `
    -Confirm                              # Optional: skip confirmation
```

#### delete-resource-group.ps1
```powershell
.\ops\delete-resource-group.ps1 `
    -ResourceGroupName "rg-leadsheet-dev" `
    -Confirm                              # Optional: skip confirmation
```

#### cost-estimation.ps1
```powershell
.\ops\cost-estimation.ps1 `
    -ResourceGroupName "rg-leadsheet-dev" `
    -ShowDetails                          # Optional: detailed breakdown
```

## CI/CD Integration

These scripts are designed for CI/CD pipeline integration:

### GitHub Actions Example

```yaml
- name: Deploy to Azure
  run: |
    pwsh -File devops/azure/scripts/deploy-all.ps1 `
      -Environment "${{ github.event.inputs.environment }}" `
      -SkipInfrastructure
```

### Azure DevOps Example

```yaml
- task: AzureCLI@2
  inputs:
    azureSubscription: 'LeadSheet-Production'
    scriptType: 'pscore'
    scriptLocation: 'scriptPath'
    scriptPath: 'devops/azure/scripts/deploy-all.ps1'
    arguments: '-Environment prod -SkipBuild'
```

## Naming Conventions

| Resource Type | Pattern | Example |
|--------------|---------|---------|
| Resource Group | `rg-{project}-{env}` | `rg-leadsheet-dev` |
| Container Registry | `acr{project}{env}{suffix}` | `acrleadsheetdevjd` |
| Container App Environment | `{project}-{env}-env` | `leadsheet-dev-env` |
| Container App | `{service-name}` | `user-service` |
| Key Vault | `kv-{project}-{env}` | `kv-leadsheet-dev` |
| Log Analytics | `log-{project}-{env}` | `log-leadsheet-dev` |
| Redis Cache | `redis-{project}-{env}` | `redis-leadsheet-dev` |

## Troubleshooting

### Common Issues

1. **"Not logged in to Azure"**
   ```powershell
   az login
   ```

2. **"Docker daemon not running"**
   - Start Docker Desktop

3. **"Resource already exists"**
   - Scripts are idempotent - safe to re-run

4. **"Permission denied on ACR"**
   ```powershell
   .\registry\acr-login.ps1 -AcrName "your-acr"
   ```

5. **"Container unhealthy after deployment"**
   ```powershell
   .\monitoring\logs-and-monitoring.ps1 -AppName "service" -ResourceGroupName "rg" -Tail 200
   ```

### Getting Help

Each script includes detailed help:

```powershell
Get-Help .\deploy\deploy-container.ps1 -Full
```

## Contributing

When adding new scripts:

1. Follow the naming conventions
2. Include full CmdletBinding with parameters
3. Add comprehensive help documentation
4. Make scripts idempotent
5. Include validation and error handling
6. Output structured data for pipeline consumption
