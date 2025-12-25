#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Loads environment variables from a .env file

.DESCRIPTION
    Reads a .env file and sets all variables as environment variables in the current session.
    This allows services to read configuration directly from environment variables.

.PARAMETER EnvFile
    Path to the .env file to load. Defaults to devops/.env.local

.PARAMETER Scope
    The scope to set variables in: Process, User, or Machine. Defaults to Process.

.EXAMPLE
    .\Load-EnvFile.ps1
    Loads variables from devops/.env.local into current process

.EXAMPLE
    .\Load-EnvFile.ps1 -EnvFile "devops/.env.docker"
    Loads variables from devops/.env.docker

.EXAMPLE
    .\Load-EnvFile.ps1 -Scope User
    Loads variables and sets them for current user (persistent)
#>

param(
    [Parameter(Mandatory = $false)]
    [string]$EnvFile = "devops/.env.local",
    
    [Parameter(Mandatory = $false)]
    [ValidateSet("Process", "User", "Machine")]
    [string]$Scope = "Process"
)

$ErrorActionPreference = "Stop"

# Resolve paths
$scriptRoot = Split-Path -Parent $PSScriptRoot
$repoRoot = Split-Path -Parent $scriptRoot

if (-not [System.IO.Path]::IsPathRooted($EnvFile)) {
    $EnvFile = Join-Path $repoRoot $EnvFile
}

# Check if file exists
if (-not (Test-Path $EnvFile)) {
    Write-Error "Environment file not found: $EnvFile"
    exit 1
}

Write-Host "Loading environment variables from: $EnvFile" -ForegroundColor Cyan
Write-Host "Scope: $Scope" -ForegroundColor Cyan
Write-Host ""

$loadedCount = 0
$skippedCount = 0

# Read and parse .env file
Get-Content $EnvFile | ForEach-Object {
    $line = $_.Trim()
    
    # Skip empty lines and comments
    if ([string]::IsNullOrWhiteSpace($line) -or $line.StartsWith("#")) {
        return
    }
    
    # Parse KEY=VALUE
    if ($line -match '^([^=]+)=(.*)$') {
        $key = $matches[1].Trim()
        $value = $matches[2].Trim()
        
        # Remove surrounding quotes if present
        if ($value.StartsWith('"') -and $value.EndsWith('"')) {
            $value = $value.Substring(1, $value.Length - 2)
        }
        elseif ($value.StartsWith("'") -and $value.EndsWith("'")) {
            $value = $value.Substring(1, $value.Length - 2)
        }
        
        try {
            # Set environment variable
            [Environment]::SetEnvironmentVariable($key, $value, $Scope)
            
            # Also set in current process if scope is not Process
            if ($Scope -ne "Process") {
                Set-Item -Path "env:${key}" -Value $value -Force
            }
            
            Write-Host "  $key = $($value.Substring(0, [Math]::Min(50, $value.Length)))$(if ($value.Length -gt 50) { '...' } else { '' })" -ForegroundColor Green
            $loadedCount++
        }
        catch {
            Write-Warning "Failed to set $key : $_"
            $skippedCount++
        }
    }
}

Write-Host ""
Write-Host "Environment variables loaded: $loadedCount" -ForegroundColor Green
if ($skippedCount -gt 0) {
    Write-Host "Skipped: $skippedCount" -ForegroundColor Yellow
}

if ($Scope -eq "Process") {
    Write-Host ""
    Write-Host "Variables are set for the current PowerShell session only." -ForegroundColor Yellow
    Write-Host "They will be lost when you close this window." -ForegroundColor Yellow
}
elseif ($Scope -eq "User") {
    Write-Host ""
    Write-Host "Variables are set for the current user and will persist across sessions." -ForegroundColor Yellow
}
elseif ($Scope -eq "Machine") {
    Write-Host ""
    Write-Host "Variables are set system-wide and will persist across sessions." -ForegroundColor Yellow
    Write-Host "Requires administrator privileges." -ForegroundColor Red
}
