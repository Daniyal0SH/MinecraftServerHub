# Minecraft Server Hub 0.2.0

A Windows desktop companion for discovering and checking Minecraft servers and browsing a moderated community resource library.

## Product scope

- Minimal dark navy / cyan visual identity based on the supplied Minecraft Server Hub logo.
- Persian, English and Turkish UI; Persian uses right-to-left layout.
- Server directory loaded from a central HTTPS API, merged with the user's local server list.
- Automatic Java Server List Ping checks, online servers sorted by lowest ping first, offline servers last.
- Java Edition server information: address, status, latency, version, player count and MOTD (where the server exposes them). Bedrock status is not implemented in this release.
- Join action copies the address and opens the installed Minecraft Launcher.
- Resource library categories are limited to schematic, resource pack, mod and modpack.
- Authenticated resource submissions enter a pending moderation queue.
- Local settings and personal servers are saved under `%AppData%\MinecraftServerHub`.
- Cheat, ESP, radar, world scanning and in-game manipulation modules are not part of this product.

## Important discovery limitation

The app does **not** scan the entire public internet. There is no complete, reliable global index of every Minecraft server. Automatic discovery means retrieving the approved directory from the project's central API and pinging those registered entries. The server directory must be seeded and maintained by the project owner/community.

## Join behavior

The current Join button copies `host:port` and attempts to open the Minecraft Launcher. It does not inject code into a running game. A true automatic one-click Java join from a separate process needs a launcher/profile integration. Minecraft Java supports the `--quickPlayMultiplayer` game argument, but that argument is consumed when a game process is launched; it cannot be retroactively applied to an already-running game. See the official 1.20 release notes: https://feedback.minecraft.net/hc/en-us/articles/16499677456781-Minecraft-Java-Edition-1-20-Trails-Tales

## Build the Windows app

Requirements: Windows 10/11 and .NET 10 SDK.

```powershell
.\run.bat
```

For a self-contained EXE publish:

```powershell
.\publish-win-x64.bat
```

Or push to GitHub. The workflow in `.github/workflows/build-windows.yml` creates the `MinecraftServerHub-win-x64-v0.2.0` artifact.

## Central API

The desktop app talks to the backend over HTTPS. It must never connect directly to MySQL and must never contain database credentials. See `backend/README-FA.md` for deployment, the schema and API routes.

The client setting `Central API URL` must point to the API root, for example:

`https://api.example.com/api/v1`

Until a backend is deployed and configured, the app remains in local mode. Server checks still work for servers manually added by the user, but the shared community directory and online resource library are unavailable.

## Verification note

The source package is assembled for GitHub Actions. This environment does not include the .NET SDK, so a local WPF compilation could not be run here. The GitHub Actions workflow is the intended Windows build validation step.
