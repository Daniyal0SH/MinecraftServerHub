using System.Windows;
using System.Windows.Controls;
using MinecraftServerHub.Models;

namespace MinecraftServerHub.Views;

public sealed class WaypointEditorWindow : Window
{
    private readonly TextBox _name = new();
    private readonly TextBox _x = new();
    private readonly TextBox _y = new();
    private readonly TextBox _z = new();
    private readonly ComboBox _dimension = new();
    public Waypoint? Result { get; private set; }

    public WaypointEditorWindow()
    {
        Title = "Add waypoint"; Width = 410; Height = 500; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (System.Windows.Media.Brush)Application.Current.FindResource("PanelBrush");
        var root = new StackPanel { Margin = new Thickness(22) };
        root.Children.Add(new TextBlock { Text = "New waypoint", FontSize = 19, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 16) });
        AddField(root, "Name", _name);
        _dimension.ItemsSource = new[] { "Overworld", "Nether", "The End", "Other" };
        _dimension.SelectedIndex = 0;
        AddField(root, "Dimension", _dimension);
        AddField(root, "X", _x);
        AddField(root, "Y", _y);
        AddField(root, "Z", _z);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var cancel = new Button { Content = "Cancel", Margin = new Thickness(0, 0, 8, 0), MinWidth = 85 };
        cancel.Click += (_, _) => DialogResult = false;
        var save = new Button { Content = "Save waypoint", MinWidth = 110, Background = (System.Windows.Media.Brush)Application.Current.FindResource("AccentBrush") };
        save.Click += (_, _) => Save();
        actions.Children.Add(cancel); actions.Children.Add(save); root.Children.Add(actions);
        Content = root;
    }

    private static void AddField(Panel panel, string label, Control control)
    {
        panel.Children.Add(new TextBlock { Text = label, FontSize = 12, Margin = new Thickness(0, 0, 0, 5), Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("MutedBrush") });
        control.Width = 340; control.Margin = new Thickness(0, 0, 0, 10); panel.Children.Add(control);
    }

    private void Save()
    {
        if (!int.TryParse(_x.Text, out var x) || !int.TryParse(_y.Text, out var y) || !int.TryParse(_z.Text, out var z))
        {
            MessageBox.Show(this, "Enter valid whole numbers for X, Y and Z.", "Invalid coordinates", MessageBoxButton.OK, MessageBoxImage.Warning); return;
        }
        Result = new Waypoint { Name = string.IsNullOrWhiteSpace(_name.Text) ? "Waypoint" : _name.Text.Trim(), Dimension = _dimension.SelectedItem?.ToString() ?? "Overworld", X = x, Y = y, Z = z };
        DialogResult = true;
    }
}
