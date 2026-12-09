# Minecraft Server Hub

**Version:** 0.1.2 preview  
**Platform:** Windows 10/11, x64  
**Framework:** .NET 10 WPF  
**Project type:** Standalone Windows desktop application

Minecraft Server Hub is a separate Windows companion app. It does not require a Fabric/Forge mod to start. This first preview focuses on real, locally available features instead of pretending that an external program can automatically read every part of a running Minecraft world.

## Included and working in this preview

- Modern WPF desktop shell with Dashboard and navigation.
- Minecraft Java Edition process detection using Windows process information (refreshed every 4 seconds).
- Add, edit and remove Java servers.
- Read-only Java Edition Server List Ping: online/offline, player count, version, MOTD and response time.
- Automatic server monitoring; default interval is 60 seconds (configurable to 30/60/120/300 seconds).
- Local waypoint manager with manual X/Y/Z entry and copy-to-clipboard.
- Local world-folder summary after selecting `level.dat` (file count, `.mca` region-file count and total size). The world is not modified.
- CPS click test inside the desktop app.
- Optional always-on-top desktop status overlay (shows only the detected game status).
- Local folders for schematics and mods/plugins.
- JSON persistence under `%AppData%\MinecraftServerHub`.

## Important limitations

A standalone desktop process cannot get the player's live coordinates, block-break events, block states, nearby entities or a rendered ESP scene merely by detecting `javaw.exe`. Minecraft does not provide those details to an unrelated desktop process through the server status protocol. A separate explicit in-game connector, a server-side API, or a supported mod/plugin would be needed for those features. This preview does **not** inject into Minecraft, read or modify its memory, provide X-ray/ESP against public servers, track hidden players, or bypass anti-cheat.

The server browser currently supports **Java Edition status ping**. Bedrock status, account login, server hosting, online content catalog, uploads, payments, cloud profiles and automatic updates are not connected in this preview. The library pages open local folders and do not claim to be an online marketplace.

## Requirements

- Windows 10 or Windows 11, x64.
- A .NET 10 SDK for local builds, or GitHub Actions to build the Windows executable online.
- Internet access only for the first NuGet restore and for pinging public servers.

## Run from source

1. Extract the ZIP.
2. Install the .NET 10 SDK (or Visual Studio 2022 with the .NET desktop development workload and .NET 10 SDK).
3. Double-click `run.bat`, or open `MinecraftServerHub.sln` in Visual Studio and press **F5**.
4. Open **Server Browser** → **Add server** and enter a name, host and port.
5. Use **Refresh all** or enable automatic monitoring in **Settings**.

Default Java server port: `25565`.

## Build a standalone EXE

On a Windows PC with the .NET 10 SDK installed, double-click `publish-win-x64.bat`. The self-contained output will be placed in:

`dist\win-x64\MinecraftServerHub.exe`

The publish script targets Windows x64 and includes the .NET runtime. The ZIP contains source code and build scripts; it does not contain a prebuilt EXE.

## Local data

The app creates these files automatically:

- `%AppData%\MinecraftServerHub\servers.json`
- `%AppData%\MinecraftServerHub\waypoints.json`
- `%AppData%\MinecraftServerHub\settings.json`

Local content folders are created under:

`%UserProfile%\Documents\MinecraftServerHub\`

## Project layout

```text
MinecraftServerHub/
├── MinecraftServerHub.sln
├── run.bat
├── publish-win-x64.bat
├── README.md
├── docs/
│   ├── ARCHITECTURE.md
│   └── ROADMAP.md
└── src/MinecraftServerHub/
    ├── App.xaml
    ├── MainWindow.xaml
    ├── MainWindow.xaml.cs
    ├── Models/
    ├── Services/
    └── Views/
```


## Build the EXE with GitHub Actions

This repository includes `.github/workflows/build-windows.yml`. GitHub Actions builds a self-contained Windows x64 executable, so the target PC does not need a separate .NET runtime installed.

1. Upload the complete `MinecraftServerHub` folder contents to the root of a GitHub repository (keep the `.github` folder).
2. Push/commit the files to the `main` or `master` branch. The workflow starts automatically.
3. Open the repository's **Actions** tab and select **Build Windows EXE**. You can also start it with **Run workflow**.
4. When the run finishes successfully, open the run and download the `MinecraftServerHub-win-x64` artifact. GitHub downloads it as a ZIP.
5. Extract that ZIP and run `MinecraftServerHub.exe` on Windows x64.

The first successful build is required before an EXE artifact exists. If the workflow reports a build error, open the failed run and inspect the **Publish self-contained EXE** step.
