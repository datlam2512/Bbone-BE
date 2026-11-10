param([string]$PgBin = 'C:\Program Files\PostgreSQL\18\bin')
$ErrorActionPreference = 'Stop'
$repoPath = Split-Path -Parent $PSScriptRoot
$configPath = Join-Path $repoPath 'src/Bbone.Api/appsettings.Local.json'
$connectionString = $env:ConnectionStrings__Database
if (-not $connectionString) {
    if (-not (Test-Path -LiteralPath $configPath)) { throw 'Configure appsettings.Local.json or ConnectionStrings__Database.' }
    $connectionString = (Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json).ConnectionStrings.Database
}
$settings = New-Object System.Data.Common.DbConnectionStringBuilder
# Use CLR accessors because PowerShell adapts this class as a dictionary.
$settings.set_ConnectionString($connectionString)
$dbHost = [string]$settings.get_Item('Host')
$dbPort = if ($settings.ContainsKey('Port')) { [string]$settings.get_Item('Port') } else { '5432' }
$dbName = [string]$settings.get_Item('Database')
$dbUser = [string]$settings.get_Item('Username')
$dumpExecutable = Join-Path $PgBin 'pg_dump.exe'
if (-not (Test-Path -LiteralPath $dumpExecutable)) { throw 'pg_dump.exe was not found; pass -PgBin.' }
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$backupDirectory = Join-Path $repoPath ".data/backups/$stamp"
New-Item -ItemType Directory -Force -Path $backupDirectory | Out-Null
$previousPassword = $env:PGPASSWORD
try {
    $env:PGPASSWORD = [string]$settings.get_Item('Password')
    $dumpPath = Join-Path $backupDirectory 'database.dump'
    & $dumpExecutable -h $dbHost -p $dbPort -U $dbUser -d $dbName --format=custom --no-owner --no-privileges "--file=$dumpPath"
    if ($LASTEXITCODE -ne 0) { throw 'pg_dump failed.' }
    $keyRoot = Join-Path $repoPath 'src/Bbone.Api/.data/keys'
    if (Test-Path -LiteralPath $keyRoot) {
        Copy-Item -LiteralPath $keyRoot -Destination (Join-Path $backupDirectory 'keyring') -Recurse
    }
    $privateFiles = Join-Path $repoPath 'src/Bbone.Api/.data/private-evidence'
    if (Test-Path -LiteralPath $privateFiles) {
        Copy-Item -LiteralPath $privateFiles -Destination (Join-Path $backupDirectory 'private-evidence') -Recurse
    }
    $publicImages = Join-Path $repoPath 'src/Bbone.Api/.data/public-media'
    if (Test-Path -LiteralPath $publicImages) {
        Copy-Item -LiteralPath $publicImages -Destination (Join-Path $backupDirectory 'public-media') -Recurse
    }
    @{ CreatedAtUtc = [DateTime]::UtcNow.ToString('O'); Database = $dbName; Host = $dbHost; Port = $dbPort } |
        ConvertTo-Json | Set-Content -LiteralPath (Join-Path $backupDirectory 'manifest.json')
    Write-Host "Backup saved: $backupDirectory"
    Write-Host 'Keep the database, keyring and private evidence together in protected backup storage.'
}
finally { $env:PGPASSWORD = $previousPassword }


