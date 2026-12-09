# Architecture — v0.2.0

## Desktop

- C# / WPF / .NET 10 for Windows 10/11 x64.
- `LocalizationService` provides Persian, English and Turkish text. Persian changes the root flow direction to RTL.
- `LocalStore` saves personal server entries and preferences under `%AppData%\MinecraftServerHub`.
- The access token is protected with Windows DPAPI for the current Windows user.
- `MinecraftServerPinger` uses Java Server List Ping (status only); it does not log in or inspect game memory. Bedrock status is not implemented in this release.
- `CentralApiClient` communicates with the backend over HTTPS.
- Server checks run with a concurrency limit and sort online servers by ascending latency; offline entries are moved below them.

## Backend

- PHP 8.2+ REST API.
- MySQL 8+ stores users, server directory entries, resource records and moderation logs.
- Passwords are hashed with PHP `password_hash`.
- API access uses short-lived HMAC-SHA256 bearer tokens.
- User-submitted servers and resources enter a pending state.
- Upload files are stored outside the public web root using random storage names.
- Only four resource types are accepted: schematic, resource_pack, mod and modpack.

## Data flow

1. The app requests approved servers from `GET /servers`.
2. It merges the response with the current user's local list.
3. It pings each Java server and sorts online servers by latency ascending; offline servers come last.
4. A signed-in user can propose a server or upload a resource.
5. A moderator approves or rejects the pending entry through the moderation API.
6. Approved resources appear in the public library and can be downloaded.

## Server discovery boundary

There is no complete, trustworthy public index containing every Minecraft server. The app discovers entries in the central directory and measures their current status/latency from the user's computer. It does not port-scan the internet.

## Join boundary

The app can copy an address and open the launcher. The current version does not authenticate as the player or inject commands into an existing game. Fully automatic Java Quick Play requires a launcher/profile integration; the Java game argument is a launch-time argument.
