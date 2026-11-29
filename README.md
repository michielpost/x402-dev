# x402-dev
List of x402 facilitators and awesome projects

Discover live facilitators and a curated list of awesome **x402 projects**.   
 
Did you develop a x402 project?   
Add it to the [`Projects.md`](./Projects.md) file. Send a PR and it will be merged and published on the website.

https://www.x402dev.com

## Live Facilitator Dashboard

View **live facilitator activity** directly in the portal — no refresh needed.  
This keeps the community up to date with active developers and facilitations.

View facilitator dashboard: https://www.x402dev.com

## Overview

The **x402 Developer Portal** is an open platform that showcases:

- **Live facilitators** — see which facilitators are currently active.
- **Awesome x402 projects** — a curated list of tools, experiments, and open-source projects built around x402.

Live updates for facilitators are available directly from the portal.

Everything is published on https://www.x402dev.com

## How to Contribute

Contributions are **welcome**! Did you develop a cool x402 project? Add it to the list!  

### Add a Project
To add a new project, edit the [`Projects.md`](./Projects.md) file and open a Pull Request (PR).  
Provide a name, link and a short 1 description or tagline.

### Add a Facilitator
To add a new facilitator, edit the [`facilitators.json`](./facilitators.json) file and open a Pull Request (PR).  
Make sure to include the required fields and follow the existing structure.

Changes to `facilitators.json` do **not** trigger a deployment: the API server reloads the file from GitHub every 10 minutes, so a merged change is live within about 10 minutes.  
Every facilitator is checked, including the ones with `"NeedsApiKey": true`. When a facilitator cannot be used without credentials, it is shown with the status **Needs API key** instead of Offline.

Coinbase is checked with the CDP credentials from configuration, so a configured key is used for the check. Set `CoinbaseOptions__ApiKeyId` (the CDP key name) and `CoinbaseOptions__ApiKeySecret` (the base64 Ed25519 key secret) as app settings or user secrets; without them Coinbase keeps reporting **Needs API key**.

#### Manual refresh
To update the live list immediately, call the refresh endpoint with the secret configured in the `AdminApi__Secret` app setting:

```
curl -X POST https://api2.x402dev.com/content/refresh -H "Content-Type: application/json" -d "{\"secret\":\"<secret>\"}"
```

The response reports whether the content changed and how many facilitators are loaded. The endpoint is disabled when no `AdminApi__Secret` is configured.

---

## Development
This project uses dotnet and EF Core with SQLite

### Migrations
Run in src:
```
dotnet ef --startup-project x402dev/Server --project x402dev.Database migrations add 
```
