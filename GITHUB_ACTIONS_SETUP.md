# ?? GitHub Actions Deployment to Azure - Setup Guide

## Overview
This guide will help you set up automated deployment from GitHub to Azure App Service using GitHub Actions and Azure Federated Identity (no secrets needed!).

## Prerequisites
? GitHub repository: `https://github.com/MikeyK65/BlazorTimeZoneHelper`
? Azure account (you're already authenticated)
? Azure CLI or Azure Portal access

---

## ?? Quick Setup (Choose One Method)

### Method 1: Using Azure CLI (Fastest - Recommended)

#### Step 1: Install Azure CLI (if not already installed)
**Windows:**
```powershell
winget install Microsoft.AzureCLI
```

**Or download:** https://aka.ms/installazurecliwindows

#### Step 2: Login to Azure
```bash
az login
```

#### Step 3: Set Your Azure Subscription
```bash
# List available subscriptions
az account list --output table

# Set the subscription you want to use
az account set --subscription "<your-subscription-id-or-name>"
```

#### Step 4: Create Azure Resources and Configure GitHub
Run this script (save as `setup-azure-github.ps1`):

```powershell
# Configuration variables
$resourceGroupName = "rg-timezone-helper"
$location = "eastus"  # Change to your preferred region
$appServicePlanName = "plan-timezone-helper"
$webAppName = "app-timezone-helper-$(Get-Random -Maximum 9999)"  # Must be globally unique
$githubOrg = "MikeyK65"
$githubRepo = "BlazorTimeZoneHelper"

# Get subscription details
$subscriptionId = (az account show --query id -o tsv)
$tenantId = (az account show --query tenantId -o tsv)

Write-Host "Creating Azure resources..." -ForegroundColor Green

# Create resource group
az group create --name $resourceGroupName --location $location

# Create App Service Plan (Free tier)
az appservice plan create `
  --name $appServicePlanName `
  --resource-group $resourceGroupName `
  --sku F1 `
  --is-linux

# Create Web App
az webapp create `
  --name $webAppName `
  --resource-group $resourceGroupName `
  --plan $appServicePlanName `
  --runtime "DOTNET:10"

Write-Host "Web App created: https://$webAppName.azurewebsites.net" -ForegroundColor Cyan

# Create Azure AD App Registration for GitHub Actions
Write-Host "Creating Azure AD App for GitHub Actions..." -ForegroundColor Green

$appId = (az ad app create --display-name "GitHub-Actions-$githubRepo" --query appId -o tsv)

# Create Service Principal
az ad sp create --id $appId

# Wait a bit for SP to propagate
Start-Sleep -Seconds 10

$objectId = (az ad sp show --id $appId --query id -o tsv)

# Assign Contributor role to the resource group
az role assignment create `
  --role Contributor `
  --assignee $objectId `
  --scope "/subscriptions/$subscriptionId/resourceGroups/$resourceGroupName"

# Create federated credential for GitHub Actions
$credentialName = "github-actions-main"
$subject = "repo:$githubOrg/${githubRepo}:ref:refs/heads/main"

$federatedCredential = @{
  name = $credentialName
  issuer = "https://token.actions.githubusercontent.com"
  subject = $subject
  audiences = @("api://AzureADTokenExchange")
} | ConvertTo-Json

$federatedCredential | Out-File -FilePath credential.json -Encoding utf8

az ad app federated-credential create `
  --id $appId `
  --parameters credential.json

Remove-Item credential.json

Write-Host "`n========================================" -ForegroundColor Yellow
Write-Host "Setup Complete! Add these to GitHub Secrets:" -ForegroundColor Green
Write-Host "========================================`n" -ForegroundColor Yellow
Write-Host "AZURE_CLIENT_ID: $appId" -ForegroundColor Cyan
Write-Host "AZURE_TENANT_ID: $tenantId" -ForegroundColor Cyan
Write-Host "AZURE_SUBSCRIPTION_ID: $subscriptionId" -ForegroundColor Cyan
Write-Host "`nWeb App Name: $webAppName" -ForegroundColor Cyan
Write-Host "Web App URL: https://$webAppName.azurewebsites.net" -ForegroundColor Cyan
Write-Host "`nUpdate .github/workflows/azure-deploy.yml with:" -ForegroundColor Yellow
Write-Host "AZURE_WEBAPP_NAME: '$webAppName'" -ForegroundColor Cyan
```

#### Step 5: Run the Setup Script
```powershell
.\setup-azure-github.ps1
```

Copy the output values - you'll need them for GitHub secrets!

---

### Method 2: Using Azure Portal (Manual Setup)

#### Step 1: Create Azure Resources

1. **Go to [Azure Portal](https://portal.azure.com)**

2. **Create Resource Group:**
   - Click "+ Create a resource"
   - Search for "Resource Group"
   - Name: `rg-timezone-helper`
   - Region: Choose closest to you
   - Click "Review + Create" ? "Create"

3. **Create App Service:**
   - Click "+ Create a resource"
   - Search for "Web App"
   - Fill in:
     - **Subscription:** Your subscription
     - **Resource Group:** `rg-timezone-helper`
     - **Name:** `app-timezone-helper-<unique-number>` (must be globally unique)
     - **Publish:** Code
     - **Runtime stack:** .NET 10 (STS)
     - **Operating System:** Linux
     - **Region:** Same as resource group
     - **Pricing plan:** Free (F1) or Basic (B1)
   - Click "Review + Create" ? "Create"

#### Step 2: Set Up Azure AD App for GitHub

1. **In Azure Portal, go to "Azure Active Directory"**

2. **Click "App registrations" ? "+ New registration"**
   - Name: `GitHub-Actions-BlazorTimeZoneHelper`
   - Supported account types: Single tenant
   - Click "Register"

3. **Note down these values:**
   - **Application (client) ID**
   - **Directory (tenant) ID**
   - Your **Subscription ID** (from Subscriptions page)

4. **Create Federated Credential:**
   - In your App registration, go to "Certificates & secrets"
   - Click "Federated credentials" tab
   - Click "+ Add credential"
   - Select "GitHub Actions deploying Azure resources"
   - Fill in:
     - **Organization:** `MikeyK65`
     - **Repository:** `BlazorTimeZoneHelper`
     - **Entity type:** Branch
     - **GitHub branch name:** `main`
     - **Name:** `github-actions-main`
   - Click "Add"

5. **Assign Role to Service Principal:**
   - Go to your Resource Group (`rg-timezone-helper`)
   - Click "Access control (IAM)"
   - Click "+ Add" ? "Add role assignment"
   - Select "Contributor" role
   - Click "Next"
   - Click "+ Select members"
   - Search for your app name: `GitHub-Actions-BlazorTimeZoneHelper`
   - Select it and click "Select"
   - Click "Review + assign"

---

## ?? Configure GitHub Secrets

1. **Go to your GitHub repository:**
   https://github.com/MikeyK65/BlazorTimeZoneHelper

2. **Click "Settings" ? "Secrets and variables" ? "Actions"**

3. **Click "New repository secret" and add these three secrets:**

   **Secret 1:**
   - Name: `AZURE_CLIENT_ID`
   - Value: `<your-application-client-id>`

   **Secret 2:**
   - Name: `AZURE_TENANT_ID`
   - Value: `<your-directory-tenant-id>`

   **Secret 3:**
   - Name: `AZURE_SUBSCRIPTION_ID`
   - Value: `<your-subscription-id>`

---

## ?? Update Workflow Configuration

1. **Edit `.github/workflows/azure-deploy.yml`**

2. **Update the `AZURE_WEBAPP_NAME` value:**
   ```yaml
   env:
     AZURE_WEBAPP_NAME: 'app-timezone-helper-1234'  # Change to YOUR actual web app name
   ```

---

## ?? Deploy Your App

### Automatic Deployment (on every push to main):
```bash
git add .
git commit -m "Set up Azure deployment"
git push origin main
```

### Manual Deployment (trigger workflow manually):
1. Go to your GitHub repository
2. Click "Actions" tab
3. Select "Deploy Blazor TimeZone Helper to Azure"
4. Click "Run workflow" ? "Run workflow"

---

## ?? Monitor Deployment

### View Workflow Progress:
1. Go to your GitHub repository
2. Click "Actions" tab
3. Click on the latest workflow run
4. Watch the build and deploy steps

### Check Deployment in Azure:
1. Go to [Azure Portal](https://portal.azure.com)
2. Navigate to your Web App
3. Go to "Deployment Center" to see deployment history

### View Your Live App:
```
https://<your-app-name>.azurewebsites.net
```

---

## ?? Troubleshooting

### Workflow fails at login step:
- ? Check that all three secrets are added correctly
- ? Verify the federated credential subject matches: `repo:MikeyK65/BlazorTimeZoneHelper:ref:refs/heads/main`
- ? Wait a few minutes after creating the service principal (propagation delay)

### Build fails:
- ? Check .NET version in workflow matches your project (.NET 10)
- ? Ensure all dependencies are in the csproj file

### Deploy succeeds but app doesn't work:
- ? Check Application Insights or App Service logs in Azure Portal
- ? Verify runtime stack is set to .NET 10 in App Service configuration

### Get detailed logs:
```bash
# View deployment logs
az webapp log tail --name <your-app-name> --resource-group rg-timezone-helper
```

---

## ?? Optional Enhancements

### Add Staging Slot:
```bash
az webapp deployment slot create \
  --name <your-app-name> \
  --resource-group rg-timezone-helper \
  --slot staging
```

### Enable Application Insights:
```bash
az monitor app-insights component create \
  --app <your-app-name>-insights \
  --location eastus \
  --resource-group rg-timezone-helper \
  --application-type web
```

### Add Custom Domain:
1. Azure Portal ? Your Web App ? Custom domains
2. Add your domain and configure DNS

---

## ?? Cost Information

**With Free Tier (F1):**
- App Service: **FREE**
- Azure AD App Registration: **FREE**
- GitHub Actions: **2,000 minutes/month FREE**
- **Total Monthly Cost: $0**

**With Basic Tier (B1):**
- App Service: ~$13/month
- Everything else: **FREE**
- **Total Monthly Cost: ~$13**

---

## ?? What Happens on Each Push

1. **Trigger:** Push to main branch
2. **Build Job:**
   - ? Checkout code
   - ? Setup .NET 10
   - ? Restore dependencies
   - ? Build project
   - ? Run tests (if any)
   - ? Publish application
   - ? Upload build artifact

3. **Deploy Job:**
   - ? Download build artifact
   - ? Login to Azure (using federated identity)
   - ? Deploy to App Service
   - ? Return deployment URL

4. **Result:** Your app is live! ??

---

## ?? Making Updates

After initial setup, deploying updates is simple:

```bash
# Make your code changes
git add .
git commit -m "Update weather feature"
git push origin main
```

GitHub Actions automatically builds and deploys! ?

---

## ?? Need Help?

- **Azure Portal:** https://portal.azure.com
- **GitHub Actions Docs:** https://docs.github.com/actions
- **Azure App Service Docs:** https://learn.microsoft.com/azure/app-service/

---

Ready to deploy? Follow the steps above and your Blazor app will be live on Azure! ??
