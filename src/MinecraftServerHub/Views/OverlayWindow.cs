using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace MinecraftServerHub.Views;

public sealed class OverlayWindow : Window
{
    private readonly Func<string> _getStatus;
    private readonly TextBlock _status;
    private readonly DispatcherTimer _timer;

    public OverlayWindow(Func<string> getStatus)
    {
        _getStatus = getStatus;
        Width = 290; Height = 104; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = SystemParameters.WorkArea.Right - Width - 20;
        Top = SystemParameters.WorkArea.Top + 25;
        var border = new Border { Background = new SolidColorBrush(Color.FromArgb(232, 14, 25, 42)), BorderBrush = new SolidColorBrush(Color.FromRgb(59, 130, 246)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14) };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = "MINECRAFT SERVER HUB", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Brushes.LightSkyBlue });
        _status = new TextBlock { Text = _getStatus(), FontSize = 14, Margin = new Thickness(0, 8, 0, 0), Foreground = Brushes.White };
        stack.Children.Add(_status);
        stack.Children.Add(new TextBlock { Text = "Drag to move · Double-click to close", FontSize = 9, Margin = new Thickness(0, 7, 0, 0), Foreground = Brushes.LightGray });
        border.Child = stack; Content = border;
        MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) Close(); else DragMove(); };
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => RefreshStatus();
        Loaded += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }

    public void RefreshStatus() => _status.Text = _getStatus();
}
