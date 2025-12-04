# Azure + GitHub Actions Setup Script
# This script creates all necessary Azure resources and configures GitHub Actions deployment

param(
    [Parameter(Mandatory=$false)]
    [string]$Location = "eastus",
    
    [Parameter(Mandatory=$false)]
    [string]$ResourceGroupName = "rg-timezone-helper",
    
    [Parameter(Mandatory=$false)]
    [string]$AppServicePlanSku = "F1",  # F1 = Free, B1 = Basic, S1 = Standard
    
    [Parameter(Mandatory=$false)]
    [string]$GitHubOrg = "MikeyK65",
    
    [Parameter(Mandatory=$false)]
    [string]$GitHubRepo = "BlazorTimeZoneHelper"
)

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Azure GitHub Actions Deployment Setup" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

# Check if Azure CLI is installed
try {
    $azVersion = az version --output tsv 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "Azure CLI not found"
    }
    Write-Host "? Azure CLI found" -ForegroundColor Green
} catch {
    Write-Host "? Azure CLI not installed" -ForegroundColor Red
    Write-Host "Please install: https://aka.ms/installazurecliwindows" -ForegroundColor Yellow
    exit 1
}

# Check if logged in to Azure
Write-Host "`nChecking Azure authentication..." -ForegroundColor Yellow
$account = az account show 2>&1 | ConvertFrom-Json
if ($LASTEXITCODE -ne 0) {
    Write-Host "Not logged in to Azure. Logging in..." -ForegroundColor Yellow
    az login
    $account = az account show 2>&1 | ConvertFrom-Json
}

$subscriptionId = $account.id
$subscriptionName = $account.name
$tenantId = $account.tenantId

Write-Host "? Logged in to Azure" -ForegroundColor Green
Write-Host "  Subscription: $subscriptionName" -ForegroundColor Gray
Write-Host "  Subscription ID: $subscriptionId" -ForegroundColor Gray
Write-Host "  Tenant ID: $tenantId`n" -ForegroundColor Gray

# Generate unique names
$uniqueSuffix = -join ((48..57) + (97..122) | Get-Random -Count 6 | ForEach-Object {[char]$_})
$appServicePlanName = "plan-timezone-$uniqueSuffix"
$webAppName = "app-timezone-$uniqueSuffix"
$appRegistrationName = "GitHub-Actions-$GitHubRepo"

Write-Host "Resource Configuration:" -ForegroundColor Yellow
Write-Host "  Location: $Location" -ForegroundColor Gray
Write-Host "  Resource Group: $ResourceGroupName" -ForegroundColor Gray
Write-Host "  App Service Plan: $appServicePlanName ($AppServicePlanSku)" -ForegroundColor Gray
Write-Host "  Web App: $webAppName" -ForegroundColor Gray
Write-Host "  App URL: https://$webAppName.azurewebsites.net`n" -ForegroundColor Cyan

$confirmation = Read-Host "Do you want to proceed? (Y/N)"
if ($confirmation -ne 'Y' -and $confirmation -ne 'y') {
    Write-Host "Setup cancelled." -ForegroundColor Yellow
    exit 0
}

# Create Resource Group
Write-Host "`n[1/6] Creating Resource Group..." -ForegroundColor Yellow
$rgExists = az group exists --name $ResourceGroupName
if ($rgExists -eq "true") {
    Write-Host "  Resource group already exists" -ForegroundColor Gray
} else {
    az group create --name $ResourceGroupName --location $Location --output none
    Write-Host "? Resource group created" -ForegroundColor Green
}

# Create App Service Plan
Write-Host "`n[2/6] Creating App Service Plan..." -ForegroundColor Yellow
az appservice plan create `
  --name $appServicePlanName `
  --resource-group $ResourceGroupName `
  --sku $AppServicePlanSku `
  --is-linux `
  --output none

Write-Host "? App Service Plan created" -ForegroundColor Green

# Create Web App
Write-Host "`n[3/6] Creating Web App..." -ForegroundColor Yellow
az webapp create `
  --name $webAppName `
  --resource-group $ResourceGroupName `
  --plan $appServicePlanName `
  --runtime "DOTNET:10" `
  --output none

# Configure Web App settings
az webapp config set `
  --name $webAppName `
  --resource-group $ResourceGroupName `
  --always-on false `
  --http20-enabled true `
  --min-tls-version 1.2 `
  --output none

Write-Host "? Web App created: https://$webAppName.azurewebsites.net" -ForegroundColor Green

# Create Azure AD App Registration
Write-Host "`n[4/6] Creating Azure AD App Registration..." -ForegroundColor Yellow

# Check if app registration already exists
$existingApp = az ad app list --display-name $appRegistrationName --query "[0].appId" -o tsv 2>&1
if ($existingApp -and $existingApp -ne "") {
    Write-Host "  App registration already exists, using existing..." -ForegroundColor Gray
    $appId = $existingApp
} else {
    $appId = az ad app create --display-name $appRegistrationName --query appId -o tsv
    Write-Host "? App registration created" -ForegroundColor Green
}

# Create Service Principal
Write-Host "`n[5/6] Creating Service Principal..." -ForegroundColor Yellow
$spExists = az ad sp show --id $appId 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host "  Service Principal already exists" -ForegroundColor Gray
} else {
    az ad sp create --id $appId --output none
    Write-Host "? Service Principal created" -ForegroundColor Green
    Write-Host "  Waiting for propagation..." -ForegroundColor Gray
    Start-Sleep -Seconds 15
}

$objectId = az ad sp show --id $appId --query id -o tsv

# Assign Contributor role
Write-Host "  Assigning Contributor role..." -ForegroundColor Gray
$scope = "/subscriptions/$subscriptionId/resourceGroups/$ResourceGroupName"
az role assignment create `
  --role Contributor `
  --assignee $objectId `
  --scope $scope `
  --output none 2>&1 | Out-Null

Write-Host "? Role assigned" -ForegroundColor Green

# Create Federated Credential for GitHub Actions
Write-Host "`n[6/6] Creating Federated Credential for GitHub Actions..." -ForegroundColor Yellow
$credentialName = "github-actions-main"
$subject = "repo:$GitHubOrg/${GitHubRepo}:ref:refs/heads/main"

# Check if credential exists
$existingCred = az ad app federated-credential list --id $appId --query "[?name=='$credentialName'].name" -o tsv 2>&1
if ($existingCred -eq $credentialName) {
    Write-Host "  Federated credential already exists" -ForegroundColor Gray
} else {
    # Create temporary JSON file for credential
    $credentialJson = @{
        name = $credentialName
        issuer = "https://token.actions.githubusercontent.com"
        subject = $subject
        audiences = @("api://AzureADTokenExchange")
        description = "GitHub Actions deployment for main branch"
    } | ConvertTo-Json -Depth 10

    $tempFile = [System.IO.Path]::GetTempFileName()
    $credentialJson | Out-File -FilePath $tempFile -Encoding utf8

    az ad app federated-credential create `
      --id $appId `
      --parameters $tempFile `
      --output none

    Remove-Item $tempFile
    Write-Host "? Federated credential created" -ForegroundColor Green
}

# Display results
Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host "  Setup Complete!" -ForegroundColor Green
Write-Host "========================================`n" -ForegroundColor Cyan

Write-Host "Your Web App is ready at:" -ForegroundColor Yellow
Write-Host "  https://$webAppName.azurewebsites.net`n" -ForegroundColor Cyan

Write-Host "Next Steps:" -ForegroundColor Yellow
Write-Host "`n1. Add these secrets to GitHub:" -ForegroundColor White
Write-Host "   Go to: https://github.com/$GitHubOrg/$GitHubRepo/settings/secrets/actions`n" -ForegroundColor Gray

Write-Host "   Secret Name: AZURE_CLIENT_ID" -ForegroundColor Cyan
Write-Host "   Value: $appId`n" -ForegroundColor White

Write-Host "   Secret Name: AZURE_TENANT_ID" -ForegroundColor Cyan
Write-Host "   Value: $tenantId`n" -ForegroundColor White

Write-Host "   Secret Name: AZURE_SUBSCRIPTION_ID" -ForegroundColor Cyan
Write-Host "   Value: $subscriptionId`n" -ForegroundColor White

Write-Host "2. Update .github/workflows/azure-deploy.yml:" -ForegroundColor White
Write-Host "   Change AZURE_WEBAPP_NAME to: '$webAppName'`n" -ForegroundColor Gray

Write-Host "3. Commit and push to trigger deployment:" -ForegroundColor White
Write-Host "   git add ." -ForegroundColor Gray
Write-Host "   git commit -m 'Configure Azure deployment'" -ForegroundColor Gray
Write-Host "   git push origin main`n" -ForegroundColor Gray

Write-Host "========================================`n" -ForegroundColor Cyan

# Create a summary file
$summaryFile = "azure-deployment-summary.txt"
$summary = @"
Azure Deployment Configuration Summary
Generated: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

Azure Resources:
- Resource Group: $ResourceGroupName
- App Service Plan: $appServicePlanName (SKU: $AppServicePlanSku)
- Web App: $webAppName
- Web App URL: https://$webAppName.azurewebsites.net

GitHub Secrets (add these to your repository):
- AZURE_CLIENT_ID: $appId
- AZURE_TENANT_ID: $tenantId
- AZURE_SUBSCRIPTION_ID: $subscriptionId

Workflow Configuration:
- Update AZURE_WEBAPP_NAME in .github/workflows/azure-deploy.yml to: $webAppName

GitHub Repository: https://github.com/$GitHubOrg/$GitHubRepo
GitHub Secrets URL: https://github.com/$GitHubOrg/$GitHubRepo/settings/secrets/actions
Azure Portal URL: https://portal.azure.com/#@$tenantId/resource$scope/overview
"@

$summary | Out-File -FilePath $summaryFile -Encoding utf8
Write-Host "Configuration summary saved to: $summaryFile" -ForegroundColor Green
Write-Host "`nReady to deploy! ??`n" -ForegroundColor Cyan
