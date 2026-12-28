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

## Docker

The [`Dockerfile`](./Dockerfile) builds and publishes the ASP.NET Core server together with the Blazor WebAssembly client. The image listens on port `8080`.

The GitHub Actions workflow [`.github/workflows/docker-image.yml`](./.github/workflows/docker-image.yml) builds the image on every push to `master`, on `v*` tags, and on manual runs, and pushes it to GitHub Container Registry as `ghcr.io/michielpost/x402-dev:latest` (plus branch, SHA and version tags). Pull requests that change the Docker files or `src` build the image without pushing.

### SQLite data

Inside the container the SQLite database is stored at `/app/data/x402dev.db`. The `/app/data` directory is declared as a volume so the database is kept outside the image and survives container updates or image rebuilds.

The image includes the repository seed database (`src/x402dev/Server/App_Data/x402dev.db`) at `/app/seed/x402dev.db`. On container start it is copied to `/app/data/x402dev.db` only when that file does not exist yet. An existing database in the persistent volume is never overwritten, so later image updates keep the current data.

When running the container (for example in Coolify), add persistent storage that mounts a volume or host directory at `/app/data`:

- Mount the directory, not the individual database file, so the SQLite `-wal` and `-shm` sidecar files are persisted too.
- Do not change the connection string unless you also mount the new location. To use another file in the mounted directory, set `ConnectionStrings__DefaultConnection` and `X402_DATA_DB` to the same path (for example `Data Source=/app/data/x402dev.db` and `X402_DATA_DB=/app/data/x402dev.db`).
- Back up the database by copying the files in the persistent volume while the container is stopped.

### Coolify

1. Create a new resource from a Docker image and use `ghcr.io/michielpost/x402-dev:latest` (make the GHCR package public or configure registry credentials in Coolify).
2. Set the exposed port to `8080`.
3. Add persistent storage with destination path `/app/data`.
4. Optionally configure the same app settings as the Azure deployment, for example `AdminApi__Secret`, `CoinbaseOptions__ApiKeyId` and `CoinbaseOptions__ApiKeySecret`.

When updating the image in Coolify, the `/app/data` persistent storage is reused, so the database is kept. The seed database in the new image is only used when the persistent storage does not contain a database yet.

---

## Development
This project uses dotnet and EF Core with SQLite

### Migrations
Run in src:
```
dotnet ef --startup-project x402dev/Server --project x402dev.Database migrations add 
```
