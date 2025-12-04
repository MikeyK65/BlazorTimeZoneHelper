# ?? Blazor TimeZone Helper - Azure Deployment Guide

## Prerequisites

Before deploying to Azure, ensure you have:

1. **Azure Account** - [Create a free account](https://azure.microsoft.com/free/)
2. **Azure Developer CLI (azd)** - [Install azd](https://learn.microsoft.com/azure/developer/azure-developer-cli/install-azd)
3. **.NET 10 SDK** - Already installed for this project
4. **Azure CLI (optional)** - For additional Azure management

### Install Azure Developer CLI

**Windows (PowerShell):**
```powershell
winget install microsoft.azd
```

**macOS (Homebrew):**
```bash
brew tap azure/azd && brew install azd
```

**Linux:**
```bash
curl -fsSL https://aka.ms/install-azd.sh | bash
```

## Quick Deployment (Recommended)

The easiest way to deploy is using Azure Developer CLI:

### 1. Login to Azure
```bash
azd auth login
```
This will open a browser window for you to sign in to your Azure account.

### 2. Initialize and Deploy
```bash
azd up
```

This single command will:
- Create a new environment
- Provision Azure resources (App Service Plan + Web App)
- Build your .NET application
- Deploy to Azure
- Display the deployment URL

You'll be prompted to:
- Choose an **Azure subscription** (if you have multiple)
- Enter an **environment name** (e.g., `prod`, `dev`, `my-timezone-app`)
- Select an **Azure region** (e.g., `eastus`, `westus2`, `westeurope`)

### 3. Access Your App
After deployment completes, azd will display:
- **Web App URL**: `https://app-<env-name>-<unique-id>.azurewebsites.net`
- **Resource Group**: Link to Azure Portal

## Step-by-Step Deployment

If you prefer more control:

### 1. Create Environment
```bash
azd env new <environment-name>
```
Example: `azd env new timezone-prod`

### 2. Preview Infrastructure Changes
```bash
azd provision --preview
```
This shows what Azure resources will be created without actually creating them.

### 3. Provision Azure Resources
```bash
azd provision
```
This creates:
- Resource Group
- App Service Plan (Free tier F1 by default)
- App Service (Linux, .NET 10)

### 4. Deploy Application
```bash
azd deploy
```
This builds and deploys your Blazor app.

## Configuration Options

### Change App Service Tier

Edit `infra/main.bicep` and modify the `appServicePlanSku` parameter:

```bicep
param appServicePlanSku string = 'B1'  // Basic tier (recommended for production)
// Options: F1 (Free), B1 (Basic), S1 (Standard), P1v2 (Premium)
```

### Custom Domain

After deployment, you can add a custom domain in the Azure Portal:
1. Navigate to your App Service
2. Go to **Custom domains**
3. Add your domain and configure DNS

### Environment Variables

To add custom configuration:
1. Azure Portal ? Your App Service ? **Configuration**
2. Add application settings as needed

## Monitoring & Management

### View Logs
```bash
azd monitor --logs
```

### Open in Azure Portal
```bash
azd monitor
```

### View Application Logs
In Azure Portal:
1. Navigate to your App Service
2. **Monitoring** ? **Log stream**
3. **Monitoring** ? **Application Insights** (if enabled)

## Cost Estimation

**Free Tier (F1):**
- Cost: **FREE**
- Limitations: 60 CPU minutes/day, 1 GB RAM, 1 GB storage
- Best for: Development/testing

**Basic Tier (B1):**
- Cost: ~$13/month
- Resources: 1.75 GB RAM, 10 GB storage
- Best for: Small production apps

**Standard Tier (S1):**
- Cost: ~$70/month
- Resources: Auto-scaling, custom domains, SSL
- Best for: Production apps with traffic

## Updating Your App

After making code changes:

```bash
azd deploy
```

This rebuilds and redeploys only your application (infrastructure stays the same).

## Cleanup

To delete all Azure resources:

```bash
azd down
```

**Warning**: This deletes all resources and data. Cannot be undone.

## Troubleshooting

### Authentication Issues
```bash
azd auth login --use-device-code
```

### View Deployment Status
```bash
azd show
```

### Check Environment Variables
```bash
azd env get-values
```

### Manual Deployment (Alternative)

If `azd` doesn't work, you can deploy manually:

1. **Build the app:**
   ```bash
   dotnet publish -c Release -o ./publish
   ```

2. **Create a zip file:**
   ```bash
   cd publish
   Compress-Archive -Path * -DestinationPath ../app.zip
   ```

3. **Deploy using Azure CLI:**
   ```bash
   az webapp deployment source config-zip --resource-group <rg-name> --name <app-name> --src app.zip
   ```

## Additional Resources

- [Azure App Service Documentation](https://learn.microsoft.com/azure/app-service/)
- [Azure Developer CLI Documentation](https://learn.microsoft.com/azure/developer/azure-developer-cli/)
- [Blazor Deployment Guide](https://learn.microsoft.com/aspnet/core/blazor/host-and-deploy/)

## Support

For Azure-specific issues:
- [Azure Support](https://azure.microsoft.com/support/)
- [Azure Community Forums](https://learn.microsoft.com/answers/products/azure)

---

**Ready to deploy?** Run `azd up` and you'll be live on Azure in minutes! ??
