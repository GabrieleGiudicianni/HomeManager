[CmdletBinding()]
param(
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\artifacts\publish'),
    [string]$ZipPath = (Join-Path $PSScriptRoot '..\artifacts\homemanager.zip')
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$projectPath = Join-Path $repositoryRoot 'src\HomeManager.Api'
$outputPath = [System.IO.Path]::GetFullPath($OutputPath)
$zipPath = [System.IO.Path]::GetFullPath($ZipPath)

if (Test-Path $outputPath) {
    Remove-Item $outputPath -Recurse -Force
}

dotnet publish $projectPath -c Release -o $outputPath

# The API project builds the Vue app and copies it into wwwroot during publish.
if (-not (Test-Path (Join-Path $outputPath 'wwwroot\index.html'))) {
    throw 'The publish output does not contain the frontend. Check the web build.'
}

New-Item -ItemType Directory -Path (Split-Path $zipPath) -Force | Out-Null
if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

Compress-Archive -Path (Join-Path $outputPath '*') -DestinationPath $zipPath

Write-Host "Publish folder: $outputPath"
Write-Host "Zip package:    $zipPath"
