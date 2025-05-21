# Create frontend (Angular)
$rootDir = "LeadSheetEcommerce"
$rootPath = Join-Path $PWD $rootDir
$frontendPath = Join-Path $rootPath "src/frontend/LeadSheetFrontend"
New-Item -ItemType Directory -Path $frontendPath -Force

if (-not (Get-Command ng -ErrorAction SilentlyContinue)) {
    Write-Warning "Angular CLI not found. Install with: npm install -g @angular/cli"
    Write-Host "Continuing without Angular setup; manually run 'ng new' later."
    $angularCliAvailable = $false
} else {
    $angularCliAvailable = $true
}


if ($angularCliAvailable) {
    try {
        Push-Location $frontendPath
        ng new LeadSheetFrontend --style=css --routing=true --skip-git --skip-tests --force
        npm install tailwindcss@latest postcss@latest autoprefixer@latest --save-dev
        npx tailwindcss init
        New-Item -ItemType File -Path "Dockerfile" -Force
        Pop-Location
    } catch {
        Write-Warning "Failed to create Angular frontend at ${frontendPath}: $_"
        Write-Host "Manually run 'ng new LeadSheetFrontend' and Tailwind setup later."
    }
} else {
    Write-Host "Skipping Angular setup due to missing Angular CLI."
}

# Create tests directory
$testsPath = Join-Path $rootPath "src/tests/e2e-tests"
New-Item -ItemType Directory -Path $testsPath -Force

# Create devops directory and files
$devopsPath = Join-Path $rootPath "devops"
New-Item -ItemType Directory -Path $devopsPath -Force
New-Item -ItemType File -Path (Join-Path $devopsPath "docker-compose.yml") -Force
New-Item -ItemType Directory -Path "$devopsPath/.github/workflows" -Force
New-Item -ItemType File -Path "$devopsPath/.github/workflows/ci-cd.yml" -Force
New-Item -ItemType Directory -Path "$devopsPath/scripts" -Force
New-Item -ItemType File -Path "$devopsPath/scripts/setup-db.sql" -Force
New-Item -ItemType File -Path "$devopsPath/scripts/deploy.sh" -Force

# Create root files
New-Item -ItemType File -Path (Join-Path $rootPath "README.md") -Force
New-Item -ItemType File -Path (Join-Path $rootPath ".gitignore") -Force -Value @"
# .NET
bin/
obj/
*.csproj.user

# Angular
node_modules/
dist/
"@

Write-Host "Project structure and NuGet packages for .NET 10 created in $rootPath"
Write-Host "Check warnings for any failed steps and manually resolve as needed."