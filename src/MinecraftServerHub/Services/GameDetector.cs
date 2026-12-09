using System.Diagnostics;
using System.Management;
using MinecraftServerHub.Models;

namespace MinecraftServerHub.Services;

public sealed class GameDetector
{
    private static readonly string[] MinecraftMarkers =
    [
        "net.minecraft.client.main.Main",
        "net.fabricmc.loader.impl.launch.knot.KnotClient",
        "net.minecraftforge.userdev.LaunchTesting",
        "cpw.mods.bootstraplauncher.BootstrapLauncher",
        "org.quiltmc.loader.impl.launch.knot.KnotClient",
        "minecraft"
    ];

    public Task<GameProcessInfo> DetectAsync() => Task.Run(Detect);

    private static GameProcessInfo Detect()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT ProcessId, Name, ExecutablePath, CommandLine FROM Win32_Process WHERE Name='javaw.exe' OR Name='java.exe'");
            using var results = searcher.Get();
            foreach (ManagementObject item in results)
            {
                var command = Convert.ToString(item["CommandLine"]) ?? "";
                var exe = Convert.ToString(item["ExecutablePath"]) ?? "";
                var name = Convert.ToString(item["Name"]) ?? "javaw.exe";
                var looksLikeMinecraft = MinecraftMarkers.Any(marker => command.Contains(marker, StringComparison.OrdinalIgnoreCase));
                if (!looksLikeMinecraft) continue;

                var pid = Convert.ToInt32(item["ProcessId"]);
                long memory = 0;
                DateTime? started = null;
                try
                {
                    using var process = Process.GetProcessById(pid);
                    memory = process.WorkingSet64 / (1024 * 1024);
                    started = process.StartTime;
                }
                catch { /* Process may exit while the snapshot is being read. */ }

                return new GameProcessInfo
                {
                    IsRunning = true,
                    ProcessId = pid,
                    ProcessName = name,
                    ExecutablePath = exe,
                    CommandLine = command,
                    MemoryMb = memory,
                    StartedAt = started
                };
            }
        }
        catch
        {
            // WMI can be unavailable or access-restricted. The UI reports no detected game.
        }

        return new GameProcessInfo();
    }
}
