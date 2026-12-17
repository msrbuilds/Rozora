# Rozora website

Run `npm ci` with Node 24, then `npm run dev`. Build with `npm run build` and inspect the static output with `npm run preview`.

## Dokploy

Use Dokploy’s **GitHub** provider with the connected `MSR_Builds` account. Select `msrbuilds/Rozora`, branch `main`, and build path `/site`. Choose **On Push** and enable **Autodeploy**. The generic Git URL alone does not configure GitHub push events.

Build with `Dockerfile` and Docker context `./site`. Serve container port 80 at https://rozora.msrbuilds.com through the reverse proxy. No runtime variables or volumes are required.

After a push, check the matching commit in **Deployments**. When it finishes, verify the release version on the [homepage](https://rozora.msrbuilds.com/) and in the [docs](https://rozora.msrbuilds.com/docs/).

The download links always use the latest GitHub Release. Keep the asset name Rozora-win-x64.zip stable. Refresh the sample screenshots in public when the app UI changes.
