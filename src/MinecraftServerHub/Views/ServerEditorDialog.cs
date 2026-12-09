using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MinecraftServerHub.Models;
using MinecraftServerHub.Services;

namespace MinecraftServerHub.Views;

public sealed class ServerEditorDialog : Window
{
    private readonly TextBox _name = new();
    private readonly TextBox _host = new();
    private readonly TextBox _port = new();
    private readonly TextBox _description = new();
    private readonly string _language;
    public ServerEntry? Result { get; private set; }

    public ServerEditorDialog(string language)
    {
        _language = language;
        Title = LocalizationService.T("addServer", language);
        Width = 490; Height = 500; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize; Background = new SolidColorBrush(Color.FromRgb(8, 15, 29));
        FlowDirection = language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var root = new StackPanel { Margin = new Thickness(24) };
        root.Children.Add(new TextBlock { Text = Title, FontSize = 21, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 18) });
        AddField(root, LocalizationService.T("name", language), _name, "My SMP");
        AddField(root, LocalizationService.T("host", language), _host, "play.example.net");
        AddField(root, LocalizationService.T("port", language), _port, "25565");
        AddField(root, LocalizationService.T("description", language), _description, "", 70);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var cancel = new Button { Content = LocalizationService.T("cancel", language), Padding = new Thickness(16, 9, 16, 9), Margin = new Thickness(0, 0, 8, 0) };
        cancel.Click += (_, _) => { DialogResult = false; };
        var save = new Button { Content = LocalizationService.T("save", language), Padding = new Thickness(16, 9, 16, 9), Background = new SolidColorBrush(Color.FromRgb(37, 99, 235)), Foreground = Brushes.White };
        save.Click += (_, _) => Save();
        buttons.Children.Add(cancel); buttons.Children.Add(save); root.Children.Add(buttons);
        Content = root;
    }

    private void AddField(Panel parent, string label, TextBox box, string placeholder, double height = 36)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(new TextBlock { Text = label, Foreground = new SolidColorBrush(Color.FromRgb(145, 164, 191)), FontSize = 11, Margin = new Thickness(0, 0, 0, 5) });
        box.Text = placeholder; box.Height = height; box.AcceptsReturn = height > 36; box.TextWrapping = TextWrapping.Wrap;
        stack.Children.Add(box); parent.Children.Add(stack);
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_name.Text) || string.IsNullOrWhiteSpace(_host.Text) || !int.TryParse(_port.Text, out var port) || port is < 1 or > 65535)
        {
            MessageBox.Show(this, "Enter a name, valid host and port (1–65535).", "Minecraft Server Hub", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Result = new ServerEntry { Name = _name.Text.Trim(), Host = _host.Text.Trim(), Port = port, Description = _description.Text.Trim(), Edition = "Java" };
        DialogResult = true;
    }
}
