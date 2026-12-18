[CmdletBinding()]
param(
    [string]$ConnectionString = 'Server=localhost\SQLEXPRESS;Database=HomeManager;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True',
    [string]$Urls = 'https://localhost:7261',
    [switch]$SkipPublish
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$publishPath = Join-Path $repositoryRoot 'artifacts\publish'

if (-not $SkipPublish) {
    & (Join-Path $PSScriptRoot 'publish.ps1') -OutputPath $publishPath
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
