using System.Windows;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using MinecraftServerHub.Services;

namespace MinecraftServerHub.Views;

public sealed class ResourceUploadDialog : Window
{
    private readonly string _language;
    private readonly TextBox _title = new();
    private readonly TextBox _description = new();
    private readonly TextBox _version = new();
    private readonly TextBox _file = new();
    private readonly ComboBox _type = new();
    public UploadResult? Result { get; private set; }

    public ResourceUploadDialog(string language, string selectedType)
    {
        _language = language;
        Title = LocalizationService.T("addResource", language);
        Width = 570; Height = 610; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize; Background = new SolidColorBrush(Color.FromRgb(8, 15, 29));
        FlowDirection = language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var root = new StackPanel { Margin = new Thickness(24) };
        root.Children.Add(new TextBlock { Text = Title, FontSize = 21, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 16) });
        AddLabel(root, LocalizationService.T("title", language), _title, "" );
        var typeStack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        typeStack.Children.Add(Label(LocalizationService.T("type", language)));
        _type.Height = 36; _type.ItemsSource = new[] { "schematic", "resource_pack", "mod", "modpack" };
        _type.SelectedItem = selectedType; typeStack.Children.Add(_type); root.Children.Add(typeStack);
        AddLabel(root, LocalizationService.T("gameVersion", language), _version, "1.21.1");
        AddLabel(root, LocalizationService.T("description", language), _description, "", 75);
        var fileStack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        fileStack.Children.Add(Label(LocalizationService.T("file", language)));
        var fileRow = new DockPanel();
        _file.IsReadOnly = true; _file.Height = 36; _file.VerticalContentAlignment = VerticalAlignment.Center;
        var browse = new Button { Content = LocalizationService.T("chooseFile", language), Padding = new Thickness(13, 8, 13, 8), Margin = new Thickness(8, 0, 0, 0) };
        browse.Click += (_, _) => BrowseFile();
        DockPanel.SetDock(browse, Dock.Right); fileRow.Children.Add(browse); fileRow.Children.Add(_file);
        fileStack.Children.Add(fileRow); root.Children.Add(fileStack);
        var note = new TextBlock { Text = "Uploads are stored as pending until a moderator approves them. Executable files are not accepted.", Foreground = new SolidColorBrush(Color.FromRgb(145, 164, 191)), FontSize = 10, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 12) };
        root.Children.Add(note);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = LocalizationService.T("cancel", language), Padding = new Thickness(16, 9, 16, 9), Margin = new Thickness(0, 0, 8, 0) };
        cancel.Click += (_, _) => DialogResult = false;
        var submit = new Button { Content = LocalizationService.T("addResource", language), Padding = new Thickness(16, 9, 16, 9), Background = new SolidColorBrush(Color.FromRgb(37, 99, 235)), Foreground = Brushes.White };
        submit.Click += (_, _) => Submit();
        buttons.Children.Add(cancel); buttons.Children.Add(submit); root.Children.Add(buttons);
        Content = root;
    }

    private static TextBlock Label(string text) => new() { Text = text, Foreground = new SolidColorBrush(Color.FromRgb(145, 164, 191)), FontSize = 11, Margin = new Thickness(0, 0, 0, 5) };

    private void AddLabel(Panel parent, string label, TextBox box, string placeholder, double height = 36)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        stack.Children.Add(Label(label)); box.Text = placeholder; box.Height = height; box.AcceptsReturn = height > 36; box.TextWrapping = TextWrapping.Wrap;
        stack.Children.Add(box); parent.Children.Add(stack);
    }

    private void BrowseFile()
    {
        var type = _type.SelectedItem?.ToString() ?? "schematic";
        var filter = type switch
        {
            "schematic" => "Schematic files (*.schem;*.schematic;*.litematic)|*.schem;*.schematic;*.litematic",
            "resource_pack" => "Resource packs (*.zip)|*.zip",
            "mod" => "Minecraft mods (*.jar)|*.jar",
            _ => "Modpacks (*.zip;*.mrpack)|*.zip;*.mrpack"
        };
        var dialog = new OpenFileDialog { Filter = filter, CheckFileExists = true };
        if (dialog.ShowDialog(this) == true) _file.Text = dialog.FileName;
    }

    private void Submit()
    {
        if (string.IsNullOrWhiteSpace(_title.Text) || string.IsNullOrWhiteSpace(_file.Text) || !File.Exists(_file.Text))
        {
            MessageBox.Show(this, "Enter a title and select a file.", "Minecraft Server Hub", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var type = _type.SelectedItem?.ToString() ?? "schematic";
        Result = new UploadResult(_title.Text.Trim(), type, _description.Text.Trim(), _version.Text.Trim(), _file.Text);
        DialogResult = true;
    }
}

public sealed record UploadResult(string Title, string Type, string Description, string Version, string FilePath);
