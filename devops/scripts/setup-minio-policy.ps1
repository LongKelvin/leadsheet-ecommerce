<#
.SYNOPSIS
    Setup MinIO bucket policy for public access to thumbnails and previews
    
.DESCRIPTION
    Creates the leadsheet bucket if it doesn't exist and sets a bucket policy
    to allow anonymous read access to:
    - leadsheets/{id}/thumbnail/* (thumbnails)
    - leadsheets/{id}/previews/* (preview images)
    - leadsheets/{id}/audio/* (audio previews)
    
    Main PDF files remain private and require authenticated access.
    
.PARAMETER Endpoint
    MinIO endpoint URL. Defaults to http://localhost:9000
    
.PARAMETER AccessKey
    MinIO access key. Defaults to MINIO_ROOT_USER from .env.local
    
.PARAMETER SecretKey
    MinIO secret key. Defaults to MINIO_ROOT_PASSWORD from .env.local
    
.PARAMETER BucketName
    Bucket name. Defaults to leadsheet-files-prod
    
.EXAMPLE
    .\setup-minio-policy.ps1
    Sets up bucket policy using defaults from .env.local
    
.EXAMPLE
    .\setup-minio-policy.ps1 -BucketName "my-bucket" -AccessKey "admin" -SecretKey "password"
    Sets up bucket policy with custom credentials
#>

param(
    [string]$Endpoint = "http://localhost:9000",
    [string]$AccessKey = "",
    [string]$SecretKey = "",
    [string]$BucketName = "leadsheet-files-prod"
)

$ErrorActionPreference = "Stop"

# Resolve repository root
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent (Split-Path -Parent $scriptDir)

# Load credentials from .env.local if not provided
if ([string]::IsNullOrEmpty($AccessKey) -or [string]::IsNullOrEmpty($SecretKey)) {
    $envFile = Join-Path $repoRoot "devops/.env.local"
    if (Test-Path $envFile) {
        Write-Host "Loading credentials from $envFile" -ForegroundColor Yellow
        Get-Content $envFile | ForEach-Object {
            $line = $_.Trim()
            if ($line -and -not $line.StartsWith("#")) {
                if ($line -match "^([^=]+)=(.*)$") {
                    $key = $matches[1].Trim()
                    $value = $matches[2].Trim() -replace '^["'']|["'']$', ''
                    if ($key -eq "MINIO_ROOT_USER" -and [string]::IsNullOrEmpty($AccessKey)) {
                        $AccessKey = $value
                    }
                    if ($key -eq "MINIO_ROOT_PASSWORD" -and [string]::IsNullOrEmpty($SecretKey)) {
                        $SecretKey = $value
                    }
                    if ($key -eq "MINIO_BUCKET_NAME" -and $BucketName -eq "leadsheet-files-prod") {
                        $BucketName = $value
                    }
                }
            }
        }
    }
}

if ([string]::IsNullOrEmpty($AccessKey) -or [string]::IsNullOrEmpty($SecretKey)) {
    Write-Error "MinIO credentials not found. Please provide -AccessKey and -SecretKey or ensure .env.local exists"
    exit 1
}

Write-Host "`n==================================================================" -ForegroundColor Cyan
Write-Host "  MinIO Bucket Policy Setup - LeadSheet E-Commerce" -ForegroundColor Cyan
Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host "Endpoint: $Endpoint" -ForegroundColor Yellow
Write-Host "Bucket: $BucketName" -ForegroundColor Yellow
Write-Host "Access Key: $AccessKey" -ForegroundColor Yellow

# Check if mc (MinIO Client) is available
$mcPath = $null
$mcCommands = @("mc", "mc.exe", "$env:USERPROFILE\mc.exe", "$env:USERPROFILE\.minio-client\mc.exe")

foreach ($cmd in $mcCommands) {
    try {
        $null = Get-Command $cmd -ErrorAction Stop
        $mcPath = $cmd
        break
    } catch {
        continue
    }
}

if (-not $mcPath) {
    Write-Host "`nMinIO Client (mc) not found. Downloading..." -ForegroundColor Yellow
    
    $mcDownloadUrl = "https://dl.min.io/client/mc/release/windows-amd64/mc.exe"
    $mcDestination = "$env:USERPROFILE\mc.exe"
    
    try {
        Invoke-WebRequest -Uri $mcDownloadUrl -OutFile $mcDestination -UseBasicParsing
        $mcPath = $mcDestination
        Write-Host "Downloaded MinIO Client to $mcDestination" -ForegroundColor Green
    } catch {
        Write-Error "Failed to download MinIO Client: $_"
        exit 1
    }
}

Write-Host "`nUsing MinIO Client: $mcPath" -ForegroundColor Gray

# Configure mc alias
Write-Host "`nConfiguring MinIO alias 'leadsheet'..." -ForegroundColor Yellow
& $mcPath alias set leadsheet $Endpoint $AccessKey $SecretKey --api S3v4

if ($LASTEXITCODE -ne 0) {
    Write-Error "Failed to configure MinIO alias"
    exit 1
}

Write-Host "MinIO alias configured successfully" -ForegroundColor Green

# Check if bucket exists, create if not
Write-Host "`nChecking bucket '$BucketName'..." -ForegroundColor Yellow
$bucketExists = & $mcPath ls leadsheet 2>&1 | Select-String -Pattern $BucketName -Quiet

if (-not $bucketExists) {
    Write-Host "Creating bucket '$BucketName'..." -ForegroundColor Yellow
    & $mcPath mb "leadsheet/$BucketName"
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to create bucket"
        exit 1
    }
    Write-Host "Bucket created successfully" -ForegroundColor Green
} else {
    Write-Host "Bucket already exists" -ForegroundColor Green
}

# Create bucket policy JSON
# This policy allows anonymous read access to specific public paths only
$policyJson = @"
{
    "Version": "2012-10-17",
    "Statement": [
        {
            "Sid": "PublicReadThumbnails",
            "Effect": "Allow",
            "Principal": {"AWS": ["*"]},
            "Action": ["s3:GetObject"],
            "Resource": ["arn:aws:s3:::$BucketName/leadsheets/*/thumbnail/*"]
        },
        {
            "Sid": "PublicReadPreviews",
            "Effect": "Allow",
            "Principal": {"AWS": ["*"]},
            "Action": ["s3:GetObject"],
            "Resource": ["arn:aws:s3:::$BucketName/leadsheets/*/previews/*"]
        },
        {
            "Sid": "PublicReadAudioPreviews",
            "Effect": "Allow",
            "Principal": {"AWS": ["*"]},
            "Action": ["s3:GetObject"],
            "Resource": ["arn:aws:s3:::$BucketName/leadsheets/*/audio/*"]
        },
        {
            "Sid": "PublicReadUserAvatars",
            "Effect": "Allow",
            "Principal": {"AWS": ["*"]},
            "Action": ["s3:GetObject"],
            "Resource": ["arn:aws:s3:::$BucketName/users/*/avatar/*"]
        }
    ]
}
"@

# Save policy to temp file
$policyFile = [System.IO.Path]::GetTempFileName()
$policyJson | Out-File -FilePath $policyFile -Encoding UTF8 -NoNewline

Write-Host "`nApplying bucket policy..." -ForegroundColor Yellow
Write-Host "Policy allows public read access to:" -ForegroundColor Gray
Write-Host "  - leadsheets/*/thumbnail/*" -ForegroundColor Gray
Write-Host "  - leadsheets/*/previews/*" -ForegroundColor Gray
Write-Host "  - leadsheets/*/audio/*" -ForegroundColor Gray
Write-Host "  - users/*/avatar/*" -ForegroundColor Gray

# Apply the policy
& $mcPath anonymous set-json $policyFile "leadsheet/$BucketName"

if ($LASTEXITCODE -ne 0) {
    Write-Warning "Failed to set policy via set-json, trying alternative method..."
    
    # Alternative: Set download policy for specific prefixes
    & $mcPath anonymous set download "leadsheet/$BucketName/leadsheets/*/thumbnail/*"
    & $mcPath anonymous set download "leadsheet/$BucketName/leadsheets/*/previews/*"
    & $mcPath anonymous set download "leadsheet/$BucketName/leadsheets/*/audio/*"
    & $mcPath anonymous set download "leadsheet/$BucketName/users/*/avatar/*"
}

# Clean up temp file
Remove-Item $policyFile -ErrorAction SilentlyContinue

# Verify policy
Write-Host "`nVerifying bucket policy..." -ForegroundColor Yellow
& $mcPath anonymous get "leadsheet/$BucketName"

Write-Host "`n==================================================================" -ForegroundColor Cyan
Write-Host "  MinIO Bucket Policy Setup Complete!" -ForegroundColor Cyan
Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host "`nPublic paths are now accessible without authentication:" -ForegroundColor Green
Write-Host "  - $Endpoint/$BucketName/leadsheets/{id}/thumbnail/{file}" -ForegroundColor Gray
Write-Host "  - $Endpoint/$BucketName/leadsheets/{id}/previews/{file}" -ForegroundColor Gray
Write-Host "  - $Endpoint/$BucketName/leadsheets/{id}/audio/{file}" -ForegroundColor Gray
Write-Host "  - $Endpoint/$BucketName/users/{id}/avatar/{file}" -ForegroundColor Gray
Write-Host "`nMain PDF files remain private (require presigned URLs)" -ForegroundColor Yellow
