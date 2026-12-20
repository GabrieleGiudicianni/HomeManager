[CmdletBinding()]
param(
    [string]$ConnectionString = '',
    [string]$Urls = 'https://localhost:7261',
    [switch]$SkipPublish
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$publishPath = Join-Path $repositoryRoot 'artifacts\publish'

if (-not $SkipPublish) {
    & (Join-Path $PSScriptRoot 'publish.ps1') -OutputPath $publishPath
}

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    $dataPath = Join-Path $repositoryRoot 'artifacts\data'
    New-Item -ItemType Directory -Path $dataPath -Force | Out-Null
    $ConnectionString = "Data Source=$(Join-Path $dataPath 'homemanager.production.db')"
}

$env:ASPNETCORE_ENVIRONMENT = 'Production'
$env:ConnectionStrings__Default = $ConnectionString

Push-Location $publishPath
try {
    dotnet HomeManager.Api.dll --urls $Urls
}
finally {
    Pop-Location
}
