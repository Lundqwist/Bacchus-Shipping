<#
.SYNOPSIS
  Builds the React client and the API into one folder that serves both from a single origin.

.EXAMPLE
  .\scripts\publish.ps1                 # -> publish\ (run with: dotnet publish\BacchusShipping.dll)
  .\scripts\publish.ps1 -ClientOnly     # only rebuild the client into server\wwwroot (for `dotnet run`)
#>
# The options you can give the script:
#   -ClientOnly  a switch (on/off): only build the React app, skip publishing the server.
#   -Output      the folder to publish into; defaults to "publish" next to the scripts folder.
param(
    [switch]$ClientOnly,
    [string]$Output = (Join-Path $PSScriptRoot '..\publish')
)
# Stop at the first error instead of carrying on.
$ErrorActionPreference = 'Stop'
# Work out the folders. $PSScriptRoot is the folder this script is in (scripts\).
$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$client = Join-Path $root 'client'
$server = Join-Path $root 'server'
$wwwroot = Join-Path $server 'wwwroot'

# Step 1: build the React app. Push-Location changes into the client folder; Pop-Location goes back,
# and "finally" makes sure we go back even if the build fails.
Push-Location $client
try {
    # Install the npm packages first if they have never been installed.
    if (-not (Test-Path node_modules)) { npm ci --no-audit --no-fund }
    npm run build
    # $LASTEXITCODE is the result of the last program; anything other than 0 means it failed.
    if ($LASTEXITCODE -ne 0) { throw 'Client build failed.' }
} finally {
    Pop-Location
}

# Step 2: replace server\wwwroot with the freshly built app, so the API server can serve it.
if (Test-Path $wwwroot) { Remove-Item $wwwroot -Recurse -Force }
Copy-Item (Join-Path $client 'build') $wwwroot -Recurse
Write-Host "Client copied to $wwwroot"

# Step 3 (unless -ClientOnly): build the server in Release mode into the output folder.
if (-not $ClientOnly) {
    dotnet publish $server -c Release -o $Output
    if ($LASTEXITCODE -ne 0) { throw 'Server publish failed.' }
    Write-Host "Published to $Output. Set ConnectionStrings__DefaultConnection and Shop__BaseUrl, then run: dotnet BacchusShipping.dll"
}
