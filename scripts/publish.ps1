<#
.SYNOPSIS
  Builds the React client and the API into one folder that serves both from a single origin.

.EXAMPLE
  .\scripts\publish.ps1                 # -> publish\ (run with: dotnet publish\BacchusShipping.dll)
  .\scripts\publish.ps1 -ClientOnly     # only rebuild the client into server\wwwroot (for `dotnet run`)
#>
param(
    [switch]$ClientOnly,
    [string]$Output = (Join-Path $PSScriptRoot '..\publish')
)
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$client = Join-Path $root 'client'
$server = Join-Path $root 'server'
$wwwroot = Join-Path $server 'wwwroot'

Push-Location $client
try {
    if (-not (Test-Path node_modules)) { npm ci --no-audit --no-fund }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Client build failed.' }
} finally {
    Pop-Location
}

if (Test-Path $wwwroot) { Remove-Item $wwwroot -Recurse -Force }
Copy-Item (Join-Path $client 'build') $wwwroot -Recurse
Write-Host "Client copied to $wwwroot"

if (-not $ClientOnly) {
    dotnet publish $server -c Release -o $Output
    if ($LASTEXITCODE -ne 0) { throw 'Server publish failed.' }
    Write-Host "Published to $Output. Set ConnectionStrings__DefaultConnection and Shop__BaseUrl, then run: dotnet BacchusShipping.dll"
}
