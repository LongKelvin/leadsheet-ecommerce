# Quick Test Runner for Local PDF Processing
# This script helps you test the PDF processor without any external setup

Write-Host ""
Write-Host "=====================================================================" -ForegroundColor Cyan
Write-Host "  PDF Processor - Local Test Runner (v2.0)" -ForegroundColor Cyan
Write-Host "  Watermarked Preview Generation" -ForegroundColor Cyan
Write-Host "=====================================================================" -ForegroundColor Cyan
Write-Host ""

# Check if virtual environment is activated
if (-not $env:VIRTUAL_ENV) {
    Write-Host "⚠️  Virtual environment not detected" -ForegroundColor Yellow
    Write-Host "Activating virtual environment..." -ForegroundColor Yellow
    
    if (Test-Path "venv\Scripts\Activate.ps1") {
        & "venv\Scripts\Activate.ps1"
        Write-Host "✅ Virtual environment activated" -ForegroundColor Green
    } else {
        Write-Host "❌ Virtual environment not found. Run: python -m venv venv" -ForegroundColor Red
        exit 1
    }
}

Write-Host ""
Write-Host "Current Setup:" -ForegroundColor Cyan
Write-Host "  Python: $(python --version 2>&1)"
Write-Host "  Working Directory: $(Get-Location)"
Write-Host "  Virtual Environment: $env:VIRTUAL_ENV"
Write-Host ""

# Check for test PDF files in current directory
$pdfFiles = Get-ChildItem -Filter "*.pdf" | Select-Object -First 5

if ($pdfFiles.Count -eq 0) {
    Write-Host "=====================================================================" -ForegroundColor Yellow
    Write-Host "  No PDF files found in current directory" -ForegroundColor Yellow
    Write-Host "=====================================================================" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Options:" -ForegroundColor Cyan
    Write-Host "  1. Generate a sample sheet music PDF (requires reportlab):" -ForegroundColor White
    Write-Host "     pip install reportlab" -ForegroundColor Gray
    Write-Host "     python generate_sample_pdf.py" -ForegroundColor Gray
    Write-Host ""
    Write-Host "  2. Copy a PDF file to this directory" -ForegroundColor White
    Write-Host ""
    Write-Host "  3. Run with full path:" -ForegroundColor White
    Write-Host "     python test_pdf_local.py C:\path\to\your\file.pdf" -ForegroundColor Gray
    Write-Host ""
    
    # Ask if user wants to generate sample
    $response = Read-Host "Generate sample sheet music PDF now? (y/n)"
    
    if ($response -eq 'y' -or $response -eq 'Y') {
        Write-Host ""
        Write-Host "Checking for reportlab..." -ForegroundColor Cyan
        
        $hasReportlab = python -c "import reportlab" 2>&1
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Installing reportlab..." -ForegroundColor Yellow
            pip install reportlab --quiet
        }
        
        Write-Host "Generating sample sheet music PDF..." -ForegroundColor Cyan
        python generate_sample_pdf.py sample_leadsheet.pdf 5
        
        if ($LASTEXITCODE -eq 0) {
            $pdfFiles = Get-ChildItem -Filter "sample_leadsheet.pdf"
        }
    } else {
        Write-Host ""
        Write-Host "Please provide a PDF file and try again." -ForegroundColor Yellow
        exit 0
    }
}

if ($pdfFiles.Count -gt 0) {
    Write-Host "=====================================================================" -ForegroundColor Green
    Write-Host "  Found PDF Files" -ForegroundColor Green
    Write-Host "=====================================================================" -ForegroundColor Green
    Write-Host ""
    
    for ($i = 0; $i -lt $pdfFiles.Count; $i++) {
        $file = $pdfFiles[$i]
        Write-Host "  [$($i + 1)] $($file.Name) - $([math]::Round($file.Length / 1KB, 2)) KB"
    }
    
    Write-Host ""
    
    if ($pdfFiles.Count -eq 1) {
        Write-Host "Testing with: $($pdfFiles[0].Name)" -ForegroundColor Cyan
        $selectedFile = $pdfFiles[0]
    } else {
        $selection = Read-Host "Select file number (1-$($pdfFiles.Count)) or press Enter for #1"
        
        if ([string]::IsNullOrWhiteSpace($selection)) {
            $selection = "1"
        }
        
        $index = [int]$selection - 1
        if ($index -ge 0 -and $index -lt $pdfFiles.Count) {
            $selectedFile = $pdfFiles[$index]
        } else {
            Write-Host "Invalid selection. Using first file." -ForegroundColor Yellow
            $selectedFile = $pdfFiles[0]
        }
    }
    
    Write-Host ""
    Write-Host "=====================================================================" -ForegroundColor Cyan
    Write-Host "  Preview Options" -ForegroundColor Cyan
    Write-Host "=====================================================================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "How many preview pages should be generated?" -ForegroundColor Cyan
    Write-Host "  [1] First page only (Default - Fast, recommended)" -ForegroundColor White
    Write-Host "  [2] All pages (Slower, for testing)" -ForegroundColor White
    Write-Host ""
    
    $previewOption = Read-Host "Select option (1-2) or press Enter for option 1"
    
    if ([string]::IsNullOrWhiteSpace($previewOption)) {
        $previewOption = "1"
    }
    
    $allPages = $false
    if ($previewOption -eq "2") {
        $allPages = $true
        Write-Host "✅ Will generate ALL pages with watermarks" -ForegroundColor Green
    } else {
        Write-Host "✅ Will generate FIRST PAGE only with watermark" -ForegroundColor Green
    }
    
    Write-Host ""
    Write-Host "=====================================================================" -ForegroundColor Cyan
    Write-Host "  Running PDF Processing Test" -ForegroundColor Cyan
    Write-Host "=====================================================================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Processing:" -ForegroundColor Cyan
    Write-Host "  📄 File: $($selectedFile.Name)"
    Write-Host "  🖼️  Thumbnail: Yes (Product card view)"
    Write-Host "  👁️  Preview: $(if ($allPages) { 'All pages' } else { 'First page only' }) with watermark"
    Write-Host ""
    
    # Run the test with appropriate flag
    if ($allPages) {
        python test_pdf_local.py $selectedFile.FullName --all-pages
    } else {
        python test_pdf_local.py $selectedFile.FullName
    }
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "=====================================================================" -ForegroundColor Green
        Write-Host "  ✅ Test Completed Successfully!" -ForegroundColor Green
        Write-Host "=====================================================================" -ForegroundColor Green
        Write-Host ""
        
        # Check output directory
        if (Test-Path "output") {
            $outputFiles = Get-ChildItem -Path "output" -Filter "*$($selectedFile.BaseName)*"
            
            if ($outputFiles.Count -gt 0) {
                Write-Host "Generated Files:" -ForegroundColor Cyan
                
                $thumbnailFile = $outputFiles | Where-Object { $_.Name -like "*_thumbnail.jpg" }
                $previewFiles = $outputFiles | Where-Object { $_.Name -like "*_preview_*.png" }
                
                if ($thumbnailFile) {
                    Write-Host "  📸 Thumbnail: $($thumbnailFile.Name) - $([math]::Round($thumbnailFile.Length / 1KB, 2)) KB" -ForegroundColor Green
                }
                
                if ($previewFiles.Count -gt 0) {
                    Write-Host "  🔒 Watermarked Previews: $($previewFiles.Count) page(s)" -ForegroundColor Yellow
                    foreach ($file in $previewFiles) {
                        Write-Host "     • $($file.Name) - $([math]::Round($file.Length / 1KB, 2)) KB"
                    }
                }
                
                Write-Host ""
                Write-Host "📂 Open output folder to view results?" -ForegroundColor Cyan
                $openFolder = Read-Host "View results now? (y/n)"
                
                if ($openFolder -eq 'y' -or $openFolder -eq 'Y') {
                    explorer.exe "output"
                }
            }
        }
        
        Write-Host ""
        Write-Host "Quality Check:" -ForegroundColor Cyan
        Write-Host "  ✅ Verify thumbnail is clear and centered" -ForegroundColor White
        Write-Host "  ✅ Verify watermark is visible and diagonal" -ForegroundColor White
        Write-Host "  ✅ Verify watermark says 'Lead Sheet Preview'" -ForegroundColor White
        Write-Host "  ✅ Verify music notation is still readable" -ForegroundColor White
        Write-Host ""
        Write-Host "Next Steps:" -ForegroundColor Cyan
        Write-Host "  • Check output quality in the output/ folder" -ForegroundColor White
        Write-Host "  • Test with different PDF files (single/multi-page)" -ForegroundColor White
        Write-Host "  • Adjust watermark opacity if needed in code" -ForegroundColor White
        Write-Host "  • See TEST_LOCAL.md for detailed testing guide" -ForegroundColor White
        Write-Host "  • See QUICK_START.md for full integration testing" -ForegroundColor White
        
    } else {
        Write-Host ""
        Write-Host "=====================================================================" -ForegroundColor Red
        Write-Host "  ❌ Test Failed" -ForegroundColor Red
        Write-Host "=====================================================================" -ForegroundColor Red
        Write-Host ""
        Write-Host "Troubleshooting:" -ForegroundColor Yellow
        Write-Host "  • Check that PyMuPDF is installed: pip install PyMuPDF==1.23.10"
        Write-Host "  • Check that Pillow is installed: pip install Pillow==11.0.0"
        Write-Host "  • Ensure fonts are available (DejaVu or Arial)"
        Write-Host "  • See error messages above for details"
        Write-Host "  • Check TEST_LOCAL.md for troubleshooting guide"
        Write-Host ""
        Write-Host "Required packages:" -ForegroundColor Cyan
        Write-Host "  pip install PyMuPDF==1.23.10 Pillow==11.0.0"
    }
} else {
    Write-Host "❌ No PDF files available for testing." -ForegroundColor Red
}

Write-Host ""