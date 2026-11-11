param([string]$AdminEmail, [switch]$SeedDemo, [ValidateRange(1, 65535)][int]$Port = 5080)
$ErrorActionPreference = 'Stop'
$repoPath = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $repoPath
Write-Host 'Starting BBONE backend...' -ForegroundColor Cyan
Write-Host "Swagger: http://localhost:$Port/swagger"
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
    $portCheck = [System.Net.Sockets.TcpClient]::new()
    try {
        $isListening = $portCheck.ConnectAsync('localhost', $Port).Wait(1000) -and $portCheck.Connected
    } catch {
        $isListening = $false
    } finally {
        $portCheck.Dispose()
    }
    if ($isListening) {
        throw "Port $Port is already in use. Stop the running API in VS Code or its terminal, or choose another port with -Port."
    }

    $buildPath = Join-Path $repoPath '.data/dev-build'
    $apiAssembly = Join-Path $buildPath 'Bbone.Api.dll'
    dotnet restore Bbone.sln --disable-parallel -m:1 -nr:false
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    dotnet build src/Bbone.Api --no-restore --output $buildPath -m:1 -nr:false -p:UseSharedCompilation=false
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = "http://localhost:$Port"
    Set-Location -LiteralPath (Join-Path $repoPath 'src/Bbone.Api')
    dotnet $apiAssembly --Migrate=true
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    dotnet $apiAssembly
}
finally { Remove-Item Env:Bootstrap__Password -ErrorAction SilentlyContinue; Remove-Item Env:Bootstrap__SeedDemoData -ErrorAction SilentlyContinue }


