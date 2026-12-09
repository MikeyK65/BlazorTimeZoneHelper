# Time Zone Helper

See the time across the time zones you care about at a glance. Pick a reference time (London) to see what it is everywhere else, highlight working hours, and check the current weather in each place.

It's a Blazor WebAssembly app on .NET 10. It runs entirely in the browser:
- **Time zones:** .NET's built-in time zone data, using IANA IDs such as `Europe/London`.
- **Settings:** saved in the browser's local storage.
- **Weather:** fetched from [Open-Meteo](https://open-meteo.com/), which needs no API key.

It's hosted as static files on Azure Static Web Apps (Free plan).

## Run locally

```powershell
dotnet watch
```

## Deploy

Pushing to `main` builds and deploys to the Static Web App, using `.github/workflows/azure-static-web-apps.yml`. Pull requests get preview environments.

**One-off setup:**
1. In the Azure portal, go to **Create a resource → Static Web App**.
   - Plan: **Free**.
   - Region: any; it only affects staging.
   - Source: **Other**. The repo already has its own workflow.
2. Open the Static Web App → **Manage deployment token**, and copy the token.
3. In this repo on GitHub, go to **Settings → Secrets and variables → Actions → New repository secret**:
   - Name: `AZURE_STATIC_WEB_APPS_API_TOKEN`
   - Value: the token from step 2.
4. Push to `main`, or run the workflow by hand from the **Actions** tab.

**Custom domain** (`timezones.mken.co.uk`):
1. In the Static Web App, go to **Custom domains → + Add → Custom domain on other DNS** and enter `timezones.mken.co.uk`.
2. In Hostinger DNS, add a record:

   | Type | Name | Points to |
   | --- | --- | --- |
   | CNAME | `timezones` | the Static Web App's `*.azurestaticapps.net` host name |

3. Back in Azure, select **Add**. Azure validates the domain and issues a free certificate.

`wwwroot/staticwebapp.config.json` sets the fallback to `index.html`, so deep links like `/settings` work. Files in `_framework` have fingerprinted names and are cached for a year.
