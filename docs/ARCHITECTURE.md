# Architecture

## Desktop application

- WPF on .NET 8, using XAML for the main shell and code-behind for this small preview.
- Windows Management Instrumentation (`System.Management`) queries Java process command lines to identify known Minecraft launch entry points.
- `MinecraftServerPinger` implements the Java Edition Server List Ping handshake and status response parsing. It does not authenticate or join a server.
- `JsonStore<T>` persists local settings, servers and waypoints as JSON in the current Windows user's AppData directory.
- Server checks run asynchronously with a concurrency limit so a slow server does not freeze the interface.

## Future connector boundary

The standalone app and the game process are intentionally separate. A future connector should have a documented local IPC protocol, explicit user opt-in, versioned message schema, and a visible connected/disconnected state. It must not silently inject into the game or claim support for data that the game/server has not exposed.

## Security principles

- No process-memory reading or writing.
- No credential collection.
- No automatic execution of downloaded JAR/EXE files.
- No server-side scan or access beyond the standard status request.
- World analysis is read-only and limited to basic filesystem metadata.
