# SheetImageService Build Test Script
# Tests Python dependencies, syntax, and basic functionality

Write-Host "=" * 80 -ForegroundColor Cyan
Write-Host "SheetImageService - Build Test Script" -ForegroundColor Cyan
Write-Host "=" * 80 -ForegroundColor Cyan

# Change to SheetImageService directory
Set-Location $PSScriptRoot

# Check Python version
Write-Host "`n[1/6] Checking Python version..." -ForegroundColor Yellow
$pythonVersion = python --version 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Python is not installed or not in PATH" -ForegroundColor Red
    exit 1
}
Write-Host "Found: $pythonVersion" -ForegroundColor Green

# Create virtual environment if it doesn't exist
Write-Host "`n[2/6] Setting up virtual environment..." -ForegroundColor Yellow
if (-not (Test-Path "venv")) {
    Write-Host "Creating new virtual environment..." -ForegroundColor Yellow
    python -m venv venv
    if ($LASTEXITCODE -ne 0) {
        Write-Host "ERROR: Failed to create virtual environment" -ForegroundColor Red
        exit 1
    }
}

# Activate virtual environment
Write-Host "Activating virtual environment..." -ForegroundColor Yellow
& .\venv\Scripts\Activate.ps1

# Upgrade pip
Write-Host "`n[3/6] Upgrading pip..." -ForegroundColor Yellow
python -m pip install --upgrade pip --quiet
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Failed to upgrade pip" -ForegroundColor Red
    exit 1
}
Write-Host "pip upgraded successfully" -ForegroundColor Green

# Install dependencies
Write-Host "`n[4/6] Installing dependencies from requirements.txt..." -ForegroundColor Yellow
pip install -r requirements.txt --quiet
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Failed to install dependencies" -ForegroundColor Red
    exit 1
}
Write-Host "All dependencies installed successfully" -ForegroundColor Green

# Run syntax checks
Write-Host "`n[5/6] Running Python syntax checks..." -ForegroundColor Yellow
$pythonFiles = Get-ChildItem -Path "app" -Filter "*.py" -Recurse
$syntaxErrors = 0

foreach ($file in $pythonFiles) {
    Write-Host "  Checking: $($file.Name)" -ForegroundColor Gray
    python -m py_compile $file.FullName 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "    SYNTAX ERROR in $($file.Name)" -ForegroundColor Red
        $syntaxErrors++
    }
}

if ($syntaxErrors -gt 0) {
    Write-Host "ERROR: Found $syntaxErrors syntax error(s)" -ForegroundColor Red
    exit 1
}
Write-Host "All Python files passed syntax check" -ForegroundColor Green

# Test imports
Write-Host "`n[6/6] Testing module imports..." -ForegroundColor Yellow

$importTests = @(
    "from app.config import settings",
    "from app.models.events import FileUploadedIntegrationEvent, SheetPreviewGeneratedEvent",
    "from app.services.pdf_processor import PDFProcessor",
    "from app.services.storage_service import StorageService",
    "from app.services.publisher import EventPublisher",
    "from app.consumers.leadsheet_consumer import LeadsheetConsumer",
    "import fitz",
    "from PIL import Image",
    "import aio_pika",
    "import boto3",
    "from fastapi import FastAPI"
)

$importErrors = 0
foreach ($import in $importTests) {
    Write-Host "  Testing: $import" -ForegroundColor Gray
    python -c "$import" 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "    IMPORT ERROR: $import" -ForegroundColor Red
        $importErrors++
    }
}

if ($importErrors -gt 0) {
    Write-Host "ERROR: Found $importErrors import error(s)" -ForegroundColor Red
    exit 1
}
Write-Host "All module imports successful" -ForegroundColor Green

# Summary
Write-Host "`n" + ("=" * 80) -ForegroundColor Cyan
Write-Host "BUILD TEST SUMMARY" -ForegroundColor Cyan
Write-Host ("=" * 80) -ForegroundColor Cyan
Write-Host "Python Version:        " -NoNewline; Write-Host $pythonVersion -ForegroundColor Green
Write-Host "Syntax Checks:         " -NoNewline; Write-Host "PASSED" -ForegroundColor Green
Write-Host "Import Tests:          " -NoNewline; Write-Host "PASSED" -ForegroundColor Green
Write-Host "Dependencies:          " -NoNewline; Write-Host "INSTALLED" -ForegroundColor Green
Write-Host "`nAll checks passed successfully!" -ForegroundColor Green
Write-Host ("=" * 80) -ForegroundColor Cyan

Write-Host "`nNext steps:" -ForegroundColor Yellow
Write-Host "  1. Run tests: pytest tests/" -ForegroundColor White
Write-Host "  2. Start service: python -m app.main" -ForegroundColor White
Write-Host "  3. Build Docker: docker build -t sheetimageservice:dev ." -ForegroundColor White
Write-Host ""
