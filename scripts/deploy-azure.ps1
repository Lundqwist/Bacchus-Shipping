<#
.SYNOPSIS
  Builds the site with publish.ps1 and deploys it to the Azure demo (App Service, free F1 plan).

.DESCRIPTION
  Needs the Azure CLI, signed in with "az login" to the subscription that holds the app.
  The app's settings (database provider, connection string, demo accounts) live in Azure, not here:
  see docs/azure.md. On start-up the app applies any new migrations to Azure SQL itself.

.EXAMPLE
  .\scripts\deploy-azure.ps1
#>
param(
    [string]$ResourceGroup = 'rg-bacchus-shipping',
    [string]$AppName = 'bacchus-shipping'
)
$ErrorActionPreference = 'Stop'

$root = Resolve-Path (Join-Path $PSScriptRoot '..')
$output = Join-Path $root 'publish'
$zip = Join-Path $root 'publish.zip'

# Step 1: build the React client into server\wwwroot, then publish the API for Linux only
# (the app runs on Linux, so the Windows and macOS native libraries are left out).
& (Join-Path $PSScriptRoot 'publish.ps1') -ClientOnly
if (Test-Path $output) { Remove-Item $output -Recurse -Force }
dotnet publish (Join-Path $root 'server') -c Release -r linux-x64 --self-contained false -o $output
if ($LASTEXITCODE -ne 0) { throw 'Server publish failed.' }

# Step 2: zip the published folder. App Service unpacks it into its wwwroot.
# tar (built into Windows) is used because Windows PowerShell's Compress-Archive writes "\" in the paths,
# which App Service on Linux refuses.
if (Test-Path $zip) { Remove-Item $zip -Force }
tar -a -c -f $zip -C $output *
if ($LASTEXITCODE -ne 0) { throw 'Zip failed.' }

# Step 3: upload the zip. App Service restarts the app with the new files.
try {
    az webapp deploy --resource-group $ResourceGroup --name $AppName --src-path $zip --type zip --clean true
    if ($LASTEXITCODE -ne 0) { throw 'Deploy failed.' }
} finally {
    Remove-Item $zip -Force -ErrorAction SilentlyContinue
}
Write-Host "Deployed. Open https://$AppName.azurewebsites.net (the first visit after a quiet spell is slow: the free tiers sleep)."
