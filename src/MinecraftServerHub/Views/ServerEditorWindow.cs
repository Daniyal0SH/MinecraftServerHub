using System.Windows;
using System.Windows.Controls;
using MinecraftServerHub.Models;

namespace MinecraftServerHub.Views;

public sealed class ServerEditorWindow : Window
{
    private readonly TextBox _name = new();
    private readonly TextBox _host = new();
    private readonly TextBox _port = new();
    private readonly ComboBox _group = new();
    public ServerEntry? Result { get; private set; }

    public ServerEditorWindow(ServerEntry? existing = null)
    {
        Title = existing == null ? "Add Minecraft server" : "Edit Minecraft server";
        Width = 430; Height = 430; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (System.Windows.Media.Brush)Application.Current.FindResource("PanelBrush");
        Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("TextBrush");

        _name.Text = existing?.Name ?? "";
        _host.Text = existing?.Host ?? "";
        _port.Text = (existing?.Port ?? 25565).ToString();
        _group.ItemsSource = new[] { "Personal", "Public", "Favorite" };
        _group.SelectedItem = existing?.Group ?? "Personal";

        var root = new StackPanel { Margin = new Thickness(22) };
        root.Children.Add(new TextBlock { Text = "Server details", FontSize = 19, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 16) });
        AddField(root, "Display name", _name);
        AddField(root, "Host or IP", _host);
        AddField(root, "Port", _port);
        AddField(root, "Group", _group);
        root.Children.Add(new TextBlock { Text = "Java Edition status ping · Default port: 25565", FontSize = 11, Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("MutedBrush"), Margin = new Thickness(0, 4, 0, 14) });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Cancel", Margin = new Thickness(0, 0, 8, 0), MinWidth = 85 };
        cancel.Click += (_, _) => { DialogResult = false; };
        var save = new Button { Content = "Save server", MinWidth = 100, Background = (System.Windows.Media.Brush)Application.Current.FindResource("AccentBrush") };
        save.Click += (_, _) => Save(existing);
        actions.Children.Add(cancel); actions.Children.Add(save); root.Children.Add(actions);
        Content = root;
    }

    private static void AddField(Panel panel, string label, Control control)
    {
        panel.Children.Add(new TextBlock { Text = label, FontSize = 12, Margin = new Thickness(0, 0, 0, 5), Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("MutedBrush") });
        control.Margin = new Thickness(0, 0, 0, 13);
        if (control is FrameworkElement element) element.Width = 360;
        panel.Children.Add(control);
    }

    private void Save(ServerEntry? existing)
    {
        var name = _name.Text.Trim();
        var host = _host.Text.Trim();
        if (name.Length == 0 || host.Length == 0)
        {
            MessageBox.Show(this, "Enter both a display name and a host.", "Missing information", MessageBoxButton.OK, MessageBoxImage.Warning); return;
        }
        if (!int.TryParse(_port.Text.Trim(), out var port) || port is < 1 or > 65535)
        {
            MessageBox.Show(this, "Port must be between 1 and 65535.", "Invalid port", MessageBoxButton.OK, MessageBoxImage.Warning); return;
        }
        Result = new ServerEntry
        {
            Id = existing?.Id ?? Guid.NewGuid(), Name = name, Host = host, Port = port,
            Group = _group.SelectedItem?.ToString() ?? "Personal", Kind = "Java",
            Status = existing?.Status ?? "Not checked", OnlinePlayers = existing?.OnlinePlayers,
            MaxPlayers = existing?.MaxPlayers, Version = existing?.Version ?? "—", Motd = existing?.Motd ?? "",
            LatencyMs = existing?.LatencyMs, LastChecked = existing?.LastChecked
        };
        DialogResult = true;
    }
}
