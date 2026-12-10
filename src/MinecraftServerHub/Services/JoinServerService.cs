using System.Diagnostics;
using System.IO;
using System.Windows;
using MinecraftServerHub.Models;

namespace MinecraftServerHub.Services;

public static class JoinServerService
{
    /// <summary>Copies the address and opens the installed Minecraft Launcher when available.</summary>
    public static bool TryOpenLauncherAndCopy(ServerEntry server)
    {
        Clipboard.SetText(server.Address);
        try
        {
            Process.Start(new ProcessStartInfo("minecraft://") { UseShellExecute = true });
            return true;
        }
        catch
        {
            var candidates = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Minecraft Launcher", "MinecraftLauncher.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Minecraft Launcher", "MinecraftLauncher.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Minecraft Launcher", "MinecraftLauncher.exe")
            };
            var launcher = candidates.FirstOrDefault(File.Exists);
            if (launcher is null) return false;
            Process.Start(new ProcessStartInfo(launcher) { UseShellExecute = true });
            return true;
        }
    }
}
