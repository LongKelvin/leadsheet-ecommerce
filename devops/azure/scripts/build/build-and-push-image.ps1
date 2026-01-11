<#
.SYNOPSIS
    Build and push Docker image to Azure Container Registry.

.DESCRIPTION
    Builds a Docker image from a Dockerfile and pushes it to ACR.
    Supports tagging with version and optional Git SHA.
    Use --NoCache to force a clean rebuild.

.PARAMETER ImageName
    Required. Name of the image (without registry prefix).
    Example: user-service, lead-service

.PARAMETER RegistryName
    Required. Name of the Azure Container Registry.

.PARAMETER DockerfilePath
    Required. Path to the Dockerfile (relative or absolute).
    Example: src/backend/UserService/UserService.Api/Dockerfile

.PARAMETER BuildContext
    Required. Docker build context directory.
    For .NET projects, typically: src/backend

.PARAMETER Tag
    Optional. Image tag.
    Default: latest
    Recommendation: Use version or timestamp (e.g., v1.2.3, 20260110)

.PARAMETER AdditionalTags
    Optional. Additional tags to apply.
    Example: @("v1.0.0", "stable")

.PARAMETER IncludeGitSha
    Optional. Add git commit SHA as a tag.
    Default: $false
    Useful for traceability in CI/CD.

.PARAMETER NoCache
    Optional. Build without using Docker cache.
    Default: $false
    Use when dependencies have changed or for clean builds.

.PARAMETER BuildArgs
    Optional. Build arguments as hashtable.
    Example: @{CONFIGURATION="Release"; RUNTIME="linux-x64"}

.EXAMPLE
    # Basic build with latest tag
    .\build-and-push-image.ps1 -ImageName "user-service" -RegistryName "acrleadsheetdev" -DockerfilePath "src/backend/UserService/UserService.Api/Dockerfile" -BuildContext "src/backend"

.EXAMPLE
    # Build with version tag and git SHA
    .\build-and-push-image.ps1 -ImageName "user-service" -RegistryName "acrleadsheetdev" -DockerfilePath "src/backend/UserService/UserService.Api/Dockerfile" -BuildContext "src/backend" -Tag "v1.2.0" -IncludeGitSha

.EXAMPLE
    # Clean build without cache
    .\build-and-push-image.ps1 -ImageName "user-service" -RegistryName "acrleadsheetdev" -DockerfilePath "src/backend/UserService/UserService.Api/Dockerfile" -BuildContext "src/backend" -NoCache

.NOTES
    Requires Docker to be running and authenticated to ACR.
    Run acr-login.ps1 before this script.
    Build context should contain all files referenced in Dockerfile.
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ImageName,

    [Parameter(Mandatory = $true)]
    [string]$RegistryName,

    [Parameter(Mandatory = $true)]
    [string]$DockerfilePath,

    [Parameter(Mandatory = $true)]
    [string]$BuildContext,

    [Parameter(Mandatory = $false)]
    [string]$Tag = "latest",

    [Parameter(Mandatory = $false)]
    [string[]]$AdditionalTags = @(),

    [Parameter(Mandatory = $false)]
    [switch]$IncludeGitSha,

    [Parameter(Mandatory = $false)]
    [switch]$NoCache,

    [Parameter(Mandatory = $false)]
    [hashtable]$BuildArgs = @{}
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Docker Build and Push" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Image:      $ImageName"
Write-Host "Registry:   $RegistryName"
Write-Host "Dockerfile: $DockerfilePath"
Write-Host "Context:    $BuildContext"
Write-Host "Tag:        $Tag"
Write-Host "No Cache:   $NoCache"

# Verify Docker is running
Write-Host "`nChecking Docker daemon..." -ForegroundColor Yellow
try {
    docker info 2>&1 | Out-Null
    Write-Host "Docker is running." -ForegroundColor Green
}
catch {
    Write-Error "Docker is not running. Please start Docker Desktop and try again."
    exit 1
}

# Get registry login server
Write-Host "Retrieving registry details..." -ForegroundColor Yellow
$loginServer = az acr show --name $RegistryName --query loginServer --output tsv

if ($LASTEXITCODE -ne 0 -or -not $loginServer) {
    Write-Error "Failed to retrieve registry details. Run acr-login.ps1 first."
    exit 1
}

# Verify Dockerfile exists
if (-not (Test-Path $DockerfilePath)) {
    Write-Error "Dockerfile not found at: $DockerfilePath"
    exit 1
}

# Verify build context exists
if (-not (Test-Path $BuildContext)) {
    Write-Error "Build context directory not found: $BuildContext"
    exit 1
}

# Build full image names with tags
$fullImageName = "$loginServer/${ImageName}:$Tag"
$allTags = @($Tag) + $AdditionalTags

# Add timestamp tag for traceability
$timestampTag = Get-Date -Format "yyyyMMddHHmmss"
$allTags += $timestampTag

# Add git SHA if requested
$gitSha = $null
if ($IncludeGitSha) {
    try {
        $gitSha = git rev-parse --short HEAD 2>$null
        if ($gitSha) {
            $allTags += $gitSha
            Write-Host "Git SHA:    $gitSha" -ForegroundColor Gray
        }
    }
    catch {
        Write-Warning "Failed to get git SHA. Skipping git tag."
    }
}

# Build Docker command arguments
$dockerArgs = @(
    "build"
    "-f", $DockerfilePath
)

# Add all tags
foreach ($t in $allTags) {
    $dockerArgs += "-t", "$loginServer/${ImageName}:$t"
}

# Add --no-cache if specified
if ($NoCache) {
    $dockerArgs += "--no-cache"
}

# Add build arguments
foreach ($key in $BuildArgs.Keys) {
    $dockerArgs += "--build-arg", "$key=$($BuildArgs[$key])"
}

# Add build context
$dockerArgs += $BuildContext

# Display build command
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Build Command:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "docker $($dockerArgs -join ' ')" -ForegroundColor Gray

# Execute build
Write-Host "`nBuilding Docker image..." -ForegroundColor Yellow
$buildStart = Get-Date

& docker @dockerArgs

if ($LASTEXITCODE -ne 0) {
    Write-Error "Docker build failed with exit code $LASTEXITCODE"
    exit 1
}

$buildDuration = (Get-Date) - $buildStart
Write-Host "Build completed in $($buildDuration.TotalSeconds.ToString('F1')) seconds!" -ForegroundColor Green

# Push all tags
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Pushing to Registry" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$pushStart = Get-Date

foreach ($t in $allTags) {
    $imageWithTag = "$loginServer/${ImageName}:$t"
    Write-Host "Pushing: $imageWithTag" -ForegroundColor Yellow
    
    docker push $imageWithTag
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to push image: $imageWithTag"
        exit 1
    }
}

$pushDuration = (Get-Date) - $pushStart
Write-Host "Push completed in $($pushDuration.TotalSeconds.ToString('F1')) seconds!" -ForegroundColor Green

# Output summary
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Build Summary" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Image:     $ImageName" -ForegroundColor White
Write-Host "Registry:  $loginServer" -ForegroundColor White
Write-Host "Tags:" -ForegroundColor White
foreach ($t in $allTags) {
    Write-Host "  - $t" -ForegroundColor Gray
}

# Output for deployment
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "Deployment Command:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "az containerapp update --name <app-name> --resource-group <rg> --image $fullImageName"

Write-Host "`nBuild and push complete!" -ForegroundColor Green

return @{
    ImageName   = $ImageName
    FullImage   = $fullImageName
    LoginServer = $loginServer
    Tags        = $allTags
    GitSha      = $gitSha
}
