# ?? Quick Start: Deploy to Azure via GitHub Actions

## ? What's Already Done
- ? GitHub repository created: https://github.com/MikeyK65/BlazorTimeZoneHelper
- ? GitHub Actions workflow created: `.github/workflows/azure-deploy.yml`
- ? You're authenticated to Azure on this machine
- ? Code builds successfully

## ?? Setup Checklist

### Step 1: Run the Setup Script (5 minutes)
```powershell
.\setup-azure-github.ps1
```

**What this does:**
- Creates Azure Resource Group
- Creates App Service Plan (Free tier)
- Creates Web App (.NET 10)
- Creates Azure AD App Registration
- Sets up Service Principal with proper permissions
- Creates GitHub federated identity credential
- Gives you the secrets to add to GitHub

**You'll need to provide:**
- Confirmation to proceed (Y/N)
- That's it! Script handles everything else

---

### Step 2: Add Secrets to GitHub (2 minutes)

The script will output three values. Add them to GitHub:

1. **Go to:** https://github.com/MikeyK65/BlazorTimeZoneHelper/settings/secrets/actions

2. **Click "New repository secret" and add each:**
   - `AZURE_CLIENT_ID`
   - `AZURE_TENANT_ID`
   - `AZURE_SUBSCRIPTION_ID`

---

### Step 3: Update Workflow File (1 minute)

1. **Open:** `.github/workflows/azure-deploy.yml`

2. **Change line 15:**
   ```yaml
   AZURE_WEBAPP_NAME: 'app-timezone-helper'    # Change to your actual app name
   ```
   To the app name from the script output (e.g., `app-timezone-abc123`)

---

### Step 4: Commit and Push (1 minute)

```bash
git add .
git commit -m "Configure Azure GitHub Actions deployment"
git push origin main
```

---

### Step 5: Watch It Deploy! ??

1. **Go to:** https://github.com/MikeyK65/BlazorTimeZoneHelper/actions
2. Click on the latest workflow run
3. Watch the magic happen! ?

---

## ?? Access Your Live App

After deployment succeeds (3-5 minutes):
```
https://app-timezone-<your-unique-id>.azurewebsites.net
```

The exact URL will be shown in:
- The script output
- `azure-deployment-summary.txt` file
- GitHub Actions workflow output

---

## ?? Troubleshooting

### Script fails?
- Make sure you're logged in: `az login`
- Check you have Owner/Contributor access to the subscription

### Workflow fails at "Login to Azure"?
- Double-check GitHub secrets are added correctly
- Wait 5 minutes after running script (Azure AD propagation)

### Build succeeds but deploy fails?
- Verify the web app name in the workflow matches the script output
- Check Azure Portal ? Your Web App ? Deployment Center for errors

---

## ?? Full Documentation

- **Detailed Guide:** `GITHUB_ACTIONS_SETUP.md`
- **Alternative Methods:** `AZURE_DEPLOYMENT.md`

---

## ?? Cost

**Free Tier (default):** $0/month
- Perfect for testing and personal projects
- 60 CPU minutes/day limit
- 1 GB RAM

**Want more?** Edit script parameter:
```powershell
.\setup-azure-github.ps1 -AppServicePlanSku "B1"  # ~$13/month
```

---

## ?? That's It!

Total time: ~10 minutes
Total cost: $0 (Free tier)
Result: Automated CI/CD pipeline to Azure! ??

---

**Ready?** Run `.\setup-azure-github.ps1` now!
