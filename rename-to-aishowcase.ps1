# PowerShell script to rename MyPortfolio to AIShowcase
# Run this from the solution root directory

Write-Host "Starting rename from MyPortfolio to AIShowcase..." -ForegroundColor Green

# Step 1: Replace namespaces in all C# files
Write-Host "`nStep 1: Updating namespaces in C# files..." -ForegroundColor Yellow
$csFiles = Get-ChildItem -Path "src","tests" -Filter "*.cs" -Recurse
foreach ($file in $csFiles) {
    $content = Get-Content $file.FullName -Raw
    if ($content -match "MyPortfolio") {
        $newContent = $content -replace "MyPortfolio", "AIShowcase"
        Set-Content -Path $file.FullName -Value $newContent -NoNewline
        Write-Host "  Updated: $($file.FullName)" -ForegroundColor Gray
    }
}

# Step 2: Replace namespaces in all Razor files
Write-Host "`nStep 2: Updating namespaces in Razor files..." -ForegroundColor Yellow
$razorFiles = Get-ChildItem -Path "src" -Filter "*.razor" -Recurse
foreach ($file in $razorFiles) {
    $content = Get-Content $file.FullName -Raw
    if ($content -match "MyPortfolio") {
        $newContent = $content -replace "MyPortfolio", "AIShowcase"
        Set-Content -Path $file.FullName -Value $newContent -NoNewline
        Write-Host "  Updated: $($file.FullName)" -ForegroundColor Gray
    }
}

# Step 3: Update _Imports.razor files
Write-Host "`nStep 3: Updating _Imports.razor files..." -ForegroundColor Yellow
$importsFiles = Get-ChildItem -Path "src" -Filter "_Imports.razor" -Recurse
foreach ($file in $importsFiles) {
    $content = Get-Content $file.FullName -Raw
    if ($content -match "MyPortfolio") {
        $newContent = $content -replace "MyPortfolio", "AIShowcase"
        Set-Content -Path $file.FullName -Value $newContent -NoNewline
        Write-Host "  Updated: $($file.FullName)" -ForegroundColor Gray
    }
}

# Step 4: Update .csproj files
Write-Host "`nStep 4: Updating .csproj files..." -ForegroundColor Yellow
$csprojFiles = Get-ChildItem -Path "src","tests" -Filter "*.csproj" -Recurse
foreach ($file in $csprojFiles) {
    $content = Get-Content $file.FullName -Raw
    if ($content -match "MyPortfolio") {
        $newContent = $content -replace "MyPortfolio", "AIShowcase"
        Set-Content -Path $file.FullName -Value $newContent -NoNewline
        Write-Host "  Updated: $($file.FullName)" -ForegroundColor Gray
    }
}

# Step 5: Rename project folders
Write-Host "`nStep 5: Renaming project folders..." -ForegroundColor Yellow
if (Test-Path "src\MyPortfolio.Web") {
    Rename-Item -Path "src\MyPortfolio.Web" -NewName "AIShowcase.Web"
    Write-Host "  Renamed: src\MyPortfolio.Web -> src\AIShowcase.Web" -ForegroundColor Gray
}
if (Test-Path "src\MyPortfolio.Shared") {
    Rename-Item -Path "src\MyPortfolio.Shared" -NewName "AIShowcase.Shared"
    Write-Host "  Renamed: src\MyPortfolio.Shared -> src\AIShowcase.Shared" -ForegroundColor Gray
}
if (Test-Path "src\MyPortfolio.Core") {
    Rename-Item -Path "src\MyPortfolio.Core" -NewName "AIShowcase.Core"
    Write-Host "  Renamed: src\MyPortfolio.Core -> src\AIShowcase.Core" -ForegroundColor Gray
}
if (Test-Path "tests\MyPortfolio.Core.Tests") {
    Rename-Item -Path "tests\MyPortfolio.Core.Tests" -NewName "AIShowcase.Core.Tests"
    Write-Host "  Renamed: tests\MyPortfolio.Core.Tests -> tests\AIShowcase.Core.Tests" -ForegroundColor Gray
}

# Step 6: Rename .csproj files
Write-Host "`nStep 6: Renaming .csproj files..." -ForegroundColor Yellow
if (Test-Path "src\AIShowcase.Web\MyPortfolio.Web.csproj") {
    Rename-Item -Path "src\AIShowcase.Web\MyPortfolio.Web.csproj" -NewName "AIShowcase.Web.csproj"
    Write-Host "  Renamed: AIShowcase.Web.csproj" -ForegroundColor Gray
}
if (Test-Path "src\AIShowcase.Shared\MyPortfolio.Shared.csproj") {
    Rename-Item -Path "src\AIShowcase.Shared\MyPortfolio.Shared.csproj" -NewName "AIShowcase.Shared.csproj"
    Write-Host "  Renamed: AIShowcase.Shared.csproj" -ForegroundColor Gray
}
if (Test-Path "src\AIShowcase.Core\MyPortfolio.Core.csproj") {
    Rename-Item -Path "src\AIShowcase.Core\MyPortfolio.Core.csproj" -NewName "AIShowcase.Core.csproj"
    Write-Host "  Renamed: AIShowcase.Core.csproj" -ForegroundColor Gray
}
if (Test-Path "tests\AIShowcase.Core.Tests\MyPortfolio.Core.Tests.csproj") {
    Rename-Item -Path "tests\AIShowcase.Core.Tests\MyPortfolio.Core.Tests.csproj" -NewName "AIShowcase.Core.Tests.csproj"
    Write-Host "  Renamed: AIShowcase.Core.Tests.csproj" -ForegroundColor Gray
}

# Step 7: Update solution file
Write-Host "`nStep 7: Updating solution file..." -ForegroundColor Yellow
if (Test-Path "MyPortfolio.sln") {
    $slnContent = Get-Content "MyPortfolio.sln" -Raw
    $newSlnContent = $slnContent -replace "MyPortfolio", "AIShowcase"
    Set-Content -Path "MyPortfolio.sln" -Value $newSlnContent -NoNewline
    Rename-Item -Path "MyPortfolio.sln" -NewName "AIShowcase.sln"
    Write-Host "  Renamed and updated: AIShowcase.sln" -ForegroundColor Gray
}

# Step 8: Update documentation files
Write-Host "`nStep 8: Updating documentation files..." -ForegroundColor Yellow
$docFiles = @("README.md", "TECHNICAL-DECISIONS-CONSOLIDATED.md")
foreach ($docFile in $docFiles) {
    if (Test-Path $docFile) {
        $content = Get-Content $docFile -Raw
        if ($content -match "MyPortfolio") {
            $newContent = $content -replace "MyPortfolio", "AIShowcase"
            Set-Content -Path $docFile -Value $newContent -NoNewline
            Write-Host "  Updated: $docFile" -ForegroundColor Gray
        }
    }
}

Write-Host "`n? Rename complete! Next steps:" -ForegroundColor Green
Write-Host "  1. Close and reopen Visual Studio" -ForegroundColor Cyan
Write-Host "  2. Open AIShowcase.sln" -ForegroundColor Cyan
Write-Host "  3. Build the solution to verify" -ForegroundColor Cyan
Write-Host "  4. Update git remote if needed:" -ForegroundColor Cyan
Write-Host "     git remote set-url origin https://github.com/AnouarHablili/AIShowcase" -ForegroundColor Gray
Write-Host "  5. Commit changes:" -ForegroundColor Cyan
Write-Host "     git add ." -ForegroundColor Gray
Write-Host "     git commit -m 'Rename solution from MyPortfolio to AIShowcase'" -ForegroundColor Gray
