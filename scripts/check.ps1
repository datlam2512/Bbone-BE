param([string]$PostgresConnection)
$ErrorActionPreference = 'Stop'
$repoPath = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $repoPath
$env:DOTNET_CLI_HOME = Join-Path $repoPath '.dotnet-home'
$env:MSBuildEnableWorkloadResolver = 'false'
$env:NUGET_PACKAGES = Join-Path $repoPath '.packages'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $repoPath '.cache/http'
$env:NUGET_SCRATCH = Join-Path $repoPath '.cache/scratch'
$env:TEMP = Join-Path $repoPath '.cache/tmp'
$env:TMP = $env:TEMP
New-Item -ItemType Directory -Force $env:TEMP | Out-Null
if ($PostgresConnection) { $env:BBONE_TEST_POSTGRES = $PostgresConnection }
try {
    dotnet restore Bbone.sln --disable-parallel -m:1 -nr:false
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    dotnet test Bbone.sln --no-restore -m:1 -nr:false -p:UseSharedCompilation=false --logger 'trx'
    exit $LASTEXITCODE
} finally { Remove-Item Env:BBONE_TEST_POSTGRES -ErrorAction SilentlyContinue }
