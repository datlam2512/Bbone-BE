param([string]$AdminEmail, [switch]$SeedDemo)
$ErrorActionPreference = 'Stop'
$repoPath = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $repoPath
Write-Host 'Starting BBONE backend...' -ForegroundColor Cyan
Write-Host 'Swagger: http://localhost:5080/swagger'
$env:DOTNET_CLI_HOME = Join-Path $repoPath '.dotnet-home'
$env:MSBuildEnableWorkloadResolver = 'false'
$env:NUGET_PACKAGES = Join-Path $repoPath '.packages'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $repoPath '.cache/http'
$env:NUGET_SCRATCH = Join-Path $repoPath '.cache/scratch'
$env:TEMP = Join-Path $repoPath '.cache/tmp'
$env:TMP = $env:TEMP
New-Item -ItemType Directory -Force $env:TEMP | Out-Null
if ($SeedDemo -and -not $AdminEmail) { throw "SeedDemo requires AdminEmail and an explicit password." }
if ($SeedDemo) { $env:Bootstrap__SeedDemoData = 'true' }
if ($AdminEmail) {
    $securePassword = Read-Host 'Bootstrap password (minimum 16 characters)' -AsSecureString
    $env:Bootstrap__Email = $AdminEmail
    $env:Bootstrap__Password = [System.Net.NetworkCredential]::new('', $securePassword).Password
}
try {
    dotnet restore Bbone.sln --disable-parallel -m:1 -nr:false
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    dotnet build src/Bbone.Api --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # Apply existing migrations before serving requests against the local database.
    dotnet run --no-build --project src/Bbone.Api --launch-profile Bbone.Api -- --Migrate=true
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    dotnet run --no-build --project src/Bbone.Api --launch-profile Bbone.Api
}
finally { Remove-Item Env:Bootstrap__Password -ErrorAction SilentlyContinue; Remove-Item Env:Bootstrap__SeedDemoData -ErrorAction SilentlyContinue }


