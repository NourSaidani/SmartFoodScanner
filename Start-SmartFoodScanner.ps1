# SmartFoodScanner local demo launcher
$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$apiProject = Join-Path $root "src\SmartFoodScanner.API\SmartFoodScanner.API.csproj"
$webDir = Join-Path $root "src\SmartFoodScanner.Web"

foreach ($command in @("dotnet", "node", "npm")) {
    if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
        throw "Required command '$command' was not found. Install the .NET 10 SDK and Node.js 22+ first."
    }
}

if (-not (Test-Path $apiProject)) { throw "API project not found: $apiProject" }
if (-not (Test-Path (Join-Path $webDir "package.json"))) { throw "Frontend package.json not found: $webDir" }

Write-Host "Starting SmartFoodScanner API and website..." -ForegroundColor Cyan
Write-Host "API:  http://localhost:5165"
Write-Host "Web:  http://localhost:5173"
Write-Host "Keep both terminal windows open while presenting." -ForegroundColor Yellow

$apiCommand = "Set-Location -LiteralPath '$root'; dotnet run --project '$apiProject'"
Start-Process -FilePath "powershell.exe" -ArgumentList @("-NoExit", "-ExecutionPolicy", "Bypass", "-Command", $apiCommand)

$webCommand = "Set-Location -LiteralPath '$webDir'; if (-not (Test-Path 'node_modules')) { npm ci }; npm run dev -- --host 127.0.0.1"
Start-Process -FilePath "powershell.exe" -ArgumentList @("-NoExit", "-ExecutionPolicy", "Bypass", "-Command", $webCommand)

Write-Host "When Vite is ready, open http://localhost:5173" -ForegroundColor Green
