# Rozora website

Run `npm ci` with Node 24, then `npm run dev`. Build with `npm run build` and inspect the static output with `npm run preview`.

## Dokploy

Use the public Git repository https://github.com/msrbuilds/Rozora.git on main. Set the build path to /site and use Dockerfile with the site directory as the build context. Serve container port 80 at https://rozora.msrbuilds.com through the reverse proxy. No runtime variables or volumes are required.

The download links always use the latest GitHub Release. Keep the asset name Rozora-win-x64.zip stable. Refresh the sample screenshots in public when the app UI changes.
