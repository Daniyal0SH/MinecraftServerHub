using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
using MinecraftServerHub.Models;
using MinecraftServerHub.Services;
using MinecraftServerHub.Views;

namespace MinecraftServerHub;

public partial class MainWindow : Window
{
    private readonly JsonStore<List<ServerEntry>> _serverStore = new("servers.json");
    private readonly JsonStore<List<Waypoint>> _waypointStore = new("waypoints.json");
    private readonly JsonStore<AppSettings> _settingsStore = new("settings.json");
    private readonly ObservableCollection<ServerEntry> _servers;
    private readonly ObservableCollection<Waypoint> _waypoints;
    private readonly MinecraftServerPinger _pinger = new();
    private readonly GameDetector _gameDetector = new();
    private readonly DispatcherTimer _monitorTimer = new();
    private readonly DispatcherTimer _gameTimer = new();
    private AppSettings _settings;
    private GameProcessInfo _game = new();
    private bool _isRefreshing;
    private string _currentPage = "Dashboard";
    private int _cpsCount;
    private readonly DispatcherTimer _cpsTimer = new();
    private TextBlock? _cpsText;
    private OverlayWindow? _overlay;
    private TextBlock? _worldPathText;
    private TextBlock? _worldSummaryText;

    public MainWindow()
    {
        InitializeComponent();
        _servers = new ObservableCollection<ServerEntry>(_serverStore.Load());
        _waypoints = new ObservableCollection<Waypoint>(_waypointStore.Load());
        _settings = _settingsStore.Load();
        BuildNavigation();
        ShowPage("Dashboard");

        _monitorTimer.Tick += async (_, _) => await RefreshAllServersAsync(false);
        _gameTimer.Interval = TimeSpan.FromSeconds(4);
        _gameTimer.Tick += async (_, _) => await RefreshGameStatusAsync();
        _cpsTimer.Interval = TimeSpan.FromSeconds(1);
        _cpsTimer.Tick += (_, _) =>
        {
            if (_cpsText != null) _cpsText.Text = $"{_cpsCount} CPS";
            _cpsCount = 0;
        };
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyMonitorSettings();
        _gameTimer.Start();
        _ = RefreshGameStatusAsync();
        if (_settings.AutoMonitor && _servers.Count > 0) _ = RefreshAllServersAsync(false);
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        SaveAll();
        _overlay?.Close();
    }

    private void BuildNavigation()
    {
        var sections = new (string Id, string Label)[]
        {
            ("Dashboard", "⌂   Dashboard"),
            ("Game Connector", "◉   Game Connector"),
            ("Cheat Tools", "✦   Cheat Tools"),
            ("ESP & Radar", "◎   ESP & Radar"),
            ("World Analyzer", "▦   World Analyzer"),
            ("Coordinates", "⌖   Coordinates"),
            ("HUD & Overlay", "▣   HUD & Overlay"),
            ("Server Browser", "☷   Server Browser"),
            ("Server Monitor", "◷   Server Monitor"),
            ("Schematic Library", "▤   Schematic Library"),
            ("Mods & Plugins", "⬡   Mods & Plugins"),
            ("Profiles", "▣   Profiles"),
            ("Settings", "⚙   Settings"),
            ("Updater", "↻   Updater")
        };

        foreach (var (id, label) in sections)
        {
            var button = new Button
            {
                Content = label,
                Tag = id,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(10, 2, 10, 2),
                Padding = new Thickness(13, 10, 8, 10),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                FontSize = 12
            };
            button.Click += Nav_Click;
            NavigationPanel.Children.Add(button);
        }
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string page) ShowPage(page);
    }

    private void ShowPage(string page)
    {
        _currentPage = page;
        PageTitle.Text = page;
        PageSubtitle.Text = page switch
        {
            "Dashboard" => "Your Minecraft companion at a glance",
            "Server Browser" => "Save servers and query their Java Edition status",
            "Server Monitor" => "Live status checks on your saved server list",
            "Game Connector" => "Detect the running Minecraft Java process",
            "Coordinates" => "Save and organize your own waypoints",
            "World Analyzer" => "Inspect basic file statistics of a local world save",
            _ => "Tools and settings for your Minecraft setup"
        };

        foreach (var child in NavigationPanel.Children.OfType<Button>())
        {
            var active = Equals(child.Tag, page);
            child.Background = active ? new SolidColorBrush(Color.FromRgb(35, 69, 116)) : Brushes.Transparent;
            child.BorderBrush = active ? new SolidColorBrush(Color.FromRgb(49, 100, 170)) : Brushes.Transparent;
        }

        ContentHost.Children.Clear();
        ContentHost.Children.Add(page switch
        {
            "Dashboard" => BuildDashboard(),
            "Game Connector" => BuildGameConnector(),
            "Server Browser" => BuildServerBrowser(),
            "Server Monitor" => BuildServerMonitor(),
            "Cheat Tools" => BuildCheatTools(),
            "ESP & Radar" => BuildConnectorNotice("ESP & Radar", "A standalone application cannot read Minecraft's live block/entity scene by itself. This module needs an explicit in-game data connector or a server-provided API. No fake radar or hidden-player scan is shown here."),
            "World Analyzer" => BuildWorldAnalyzer(),
            "Coordinates" => BuildWaypointsPage(),
            "HUD & Overlay" => BuildOverlayPage(),
            "Schematic Library" => BuildLocalLibraryPage("Schematics", "schematics"),
            "Mods & Plugins" => BuildLocalLibraryPage("Mods & Plugins", "mods-plugins"),
            "Profiles" => BuildProfilesPage(),
            "Settings" => BuildSettingsPage(),
            "Updater" => BuildConnectorNotice("Updater", "Automatic updates need a hosted release manifest and signed application packages. This local preview does not download or execute updates."),
            _ => BuildDashboard()
        });
    }

    private UIElement BuildDashboard()
    {
        var root = new StackPanel { Margin = new Thickness(0, 6, 0, 20) };
        var cards = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 18) };
        cards.Children.Add(CreateStatCard("MINECRAFT", _game.IsRunning ? "Running" : "Not detected", _game.IsRunning ? $"PID {_game.ProcessId} · {_game.MemoryMb:N0} MB" : "Open Minecraft Java Edition"));
        cards.Children.Add(CreateStatCard("SAVED SERVERS", _servers.Count.ToString(), "Local server list"));
        cards.Children.Add(CreateStatCard("ONLINE SERVERS", _servers.Count(s => s.Status == "Online").ToString(), "Last known status"));
        root.Children.Add(cards);

        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var serverPanel = MakePanel("Your servers", "Checks use the public Java status protocol.");
        var list = new DataGrid { ItemsSource = _servers, Height = 280, Margin = new Thickness(0, 10, 0, 0) };
        list.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        list.Columns.Add(new DataGridTextColumn { Header = "Address", Binding = new System.Windows.Data.Binding("Address"), Width = new DataGridLength(1.2, DataGridLengthUnitType.Star) });
        list.Columns.Add(new DataGridTextColumn { Header = "Status", Binding = new System.Windows.Data.Binding("Status"), Width = 90 });
        WrapPanelContent(serverPanel, list);
        Grid.SetColumn(serverPanel, 0);
        row.Children.Add(serverPanel);

        var quick = MakePanel("Quick actions", "Jump into the most-used areas.");
        var quickStack = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        quickStack.Children.Add(QuickButton("Open Server Browser", "Server Browser"));
        quickStack.Children.Add(QuickButton("Manage Coordinates", "Coordinates"));
        quickStack.Children.Add(QuickButton("Check Minecraft", "Game Connector"));
        quickStack.Children.Add(QuickButton("Open Settings", "Settings"));
        AddPanelBody(quick, quickStack);
        Grid.SetColumn(quick, 1);
        row.Children.Add(quick);
        root.Children.Add(row);

        var note = MakePanel("About this build", "Version 0.1.0");
        AddPanelBody(note, new TextBlock
        {
            Text = "This is a standalone companion app. It detects the Minecraft Java process and queries server status. Live in-game coordinates, block breaking events, ESP and entity data require a separate, explicit connector; they are not inferred or fabricated by this app.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Brush)FindResource("MutedBrush"),
            Margin = new Thickness(0, 12, 0, 2),
            FontSize = 12
        });
        root.Children.Add(note);
        return root;
    }

    private UIElement BuildGameConnector()
    {
        var root = new StackPanel();
        var panel = MakePanel("Minecraft process", "Automatic detection runs every 4 seconds.");
        var details = new StackPanel { Margin = new Thickness(0, 16, 0, 0) };
        details.Children.Add(DetailRow("Status", _game.DisplayStatus));
        details.Children.Add(DetailRow("Process", _game.ProcessName));
        details.Children.Add(DetailRow("Process ID", _game.ProcessId?.ToString() ?? "—"));
        details.Children.Add(DetailRow("Memory", _game.IsRunning ? $"{_game.MemoryMb:N0} MB" : "—"));
        details.Children.Add(DetailRow("Started", _game.StartedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "—"));
        details.Children.Add(DetailRow("Executable", string.IsNullOrWhiteSpace(_game.ExecutablePath) ? "—" : _game.ExecutablePath));
        AddPanelBody(panel, details);
        root.Children.Add(panel);
        var button = Accent("Refresh detection");
        button.HorizontalAlignment = HorizontalAlignment.Left;
        button.Margin = new Thickness(0, 14, 0, 0);
        button.Click += async (_, _) => await RefreshGameStatusAsync();
        root.Children.Add(button);
        root.Children.Add(InfoPanel("Connection scope", "The connector currently detects Java Edition processes only. It does not inject code, read process memory, alter gameplay or bypass server protections."));
        return root;
    }

    private UIElement BuildServerBrowser()
    {
        var root = new DockPanel();
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var add = Accent("+ Add server"); add.Margin = new Thickness(0, 0, 8, 0); add.Click += (_, _) => AddServer();
        var edit = new Button { Content = "Edit selected", Margin = new Thickness(0, 0, 8, 0) }; edit.Click += (_, _) => EditSelectedServer();
        var delete = new Button { Content = "Remove", Margin = new Thickness(0, 0, 8, 0) }; delete.Click += (_, _) => DeleteSelectedServer();
        var refresh = new Button { Content = "Refresh all" }; refresh.Click += async (_, _) => await RefreshAllServersAsync(true);
        toolbar.Children.Add(add); toolbar.Children.Add(edit); toolbar.Children.Add(delete); toolbar.Children.Add(refresh);
        DockPanel.SetDock(toolbar, Dock.Top); root.Children.Add(toolbar);

        var footer = new TextBlock { Text = "Java Edition · Default port 25565 · Status checks are read-only", Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 10, 0, 0), FontSize = 11 };
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
        var grid = CreateServerGrid();
        root.Children.Add(grid);
        return root;
    }

    private UIElement BuildServerMonitor()
    {
        var root = new StackPanel();
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var refresh = Accent("Check now"); refresh.Click += async (_, _) => await RefreshAllServersAsync(true);
        var toggle = new Button { Content = _monitorTimer.IsEnabled ? "Pause monitoring" : "Resume monitoring", Margin = new Thickness(8, 0, 0, 0) };
        toggle.Click += (_, _) =>
        {
            if (_monitorTimer.IsEnabled) _monitorTimer.Stop(); else _monitorTimer.Start();
            toggle.Content = _monitorTimer.IsEnabled ? "Pause monitoring" : "Resume monitoring";
        };
        toolbar.Children.Add(refresh); toolbar.Children.Add(toggle); root.Children.Add(toolbar);
        root.Children.Add(CreateServerGrid());
        root.Children.Add(InfoPanel("Monitoring interval", $"Automatic checks run every {_settings.MonitorIntervalSeconds} seconds. You can change the interval in Settings."));
        return root;
    }

    private DataGrid CreateServerGrid()
    {
        var grid = new DataGrid { ItemsSource = _servers, MinHeight = 360, SelectionMode = DataGridSelectionMode.Single };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Address", Binding = new System.Windows.Data.Binding("Address"), Width = new DataGridLength(1.2, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Status", Binding = new System.Windows.Data.Binding("Status"), Width = 105 });
        grid.Columns.Add(new DataGridTextColumn { Header = "Players", Binding = new System.Windows.Data.Binding("PlayersText"), Width = 85 });
        grid.Columns.Add(new DataGridTextColumn { Header = "Version", Binding = new System.Windows.Data.Binding("Version"), Width = 120 });
        grid.Columns.Add(new DataGridTextColumn { Header = "Ping", Binding = new System.Windows.Data.Binding("LatencyMs") { StringFormat = "{0} ms" }, Width = 85 });
        grid.Columns.Add(new DataGridTextColumn { Header = "Last checked", Binding = new System.Windows.Data.Binding("LastChecked") { StringFormat = "HH:mm:ss" }, Width = 110 });
        return grid;
    }

    private UIElement BuildCheatTools()
    {
        var root = new StackPanel();
        var note = InfoPanel("Fair-play tools", "This standalone build contains safe utilities. It does not include X-ray, hidden-base discovery, player tracking through walls or anti-cheat bypass features.");
        root.Children.Add(note);
        var cps = MakePanel("CPS click test", "Measure your clicks per second in this app.");
        var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        _cpsText = new TextBlock { Text = "0 CPS", FontSize = 26, FontWeight = FontWeights.SemiBold, Width = 140, VerticalAlignment = VerticalAlignment.Center };
        var click = Accent("Click to test"); click.Click += (_, _) => _cpsCount++;
        var reset = new Button { Content = "Reset", Margin = new Thickness(8, 0, 0, 0) }; reset.Click += (_, _) => { _cpsCount = 0; if (_cpsText != null) _cpsText.Text = "0 CPS"; };
        line.Children.Add(_cpsText); line.Children.Add(click); line.Children.Add(reset);
        AddPanelBody(cps, line); root.Children.Add(cps); _cpsTimer.Start();
        root.Children.Add(InfoPanel("More utilities", "Waypoints and coordinate notes are available under Coordinates. A live HUD needs an approved game-data connector; this build will not guess the player's coordinates."));
        return root;
    }

    private UIElement BuildWorldAnalyzer()
    {
        var root = new StackPanel();
        var panel = MakePanel("Analyze a local world folder", "Select the level.dat file from a world you own or are authorized to inspect.");
        var pathLine = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        var choose = Accent("Choose level.dat");
        DockPanel.SetDock(choose, Dock.Right);
        choose.Click += (_, _) => AnalyzeWorld();
        pathLine.Children.Add(choose);
        _worldPathText = new TextBlock { Text = "No world selected", Foreground = (Brush)FindResource("MutedBrush"), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 14, 0) };
        pathLine.Children.Add(_worldPathText);
        AddPanelBody(panel, pathLine);
        root.Children.Add(panel);

        var results = MakePanel("World file summary", "The analyzer reads file names and sizes only; it does not modify world data.");
        _worldSummaryText = new TextBlock { Text = "Choose a world to see its folder statistics.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 0), Foreground = (Brush)FindResource("MutedBrush") };
        AddPanelBody(results, _worldSummaryText);
        root.Children.Add(results);
        return root;
    }

    private void AnalyzeWorld()
    {
        var dialog = new OpenFileDialog { Title = "Select level.dat from your Minecraft world", Filter = "Minecraft world metadata|level.dat|All files|*.*", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;
        var folder = Path.GetDirectoryName(dialog.FileName)!;
        if (_worldPathText != null) _worldPathText.Text = folder;
        if (_worldSummaryText == null) return;
        _worldSummaryText.Text = "Analyzing folder…";
        try
        {
            var files = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).ToList();
            long bytes = 0;
            foreach (var file in files) { try { bytes += new FileInfo(file).Length; } catch { } }
            var regions = files.Count(f => Path.GetExtension(f).Equals(".mca", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(Path.GetFileName(Path.GetDirectoryName(f)), "region", StringComparison.OrdinalIgnoreCase));
            var sizeText = bytes >= 1024L * 1024 * 1024 ? $"{bytes / 1024d / 1024 / 1024:N2} GB" : $"{bytes / 1024d / 1024:N1} MB";
            _worldSummaryText.Text = $"World folder: {folder}\nTotal files: {files.Count:N0}\nRegion files: {regions:N0}\nTotal folder size: {sizeText}\n\nNo world files were changed.";
            FooterStatus.Text = "World analysis complete";
        }
        catch (Exception ex) { _worldSummaryText.Text = "Could not read folder: " + ex.Message; }
    }

    private UIElement BuildWaypointsPage()
    {
        var root = new DockPanel();
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        var add = Accent("+ Add waypoint"); add.Click += (_, _) => AddWaypoint();
        var copy = new Button { Content = "Copy coordinates", Margin = new Thickness(8, 0, 0, 0) }; copy.Click += (_, _) => CopySelectedWaypoint();
        var remove = new Button { Content = "Remove", Margin = new Thickness(8, 0, 0, 0) }; remove.Click += (_, _) => RemoveSelectedWaypoint();
        toolbar.Children.Add(add); toolbar.Children.Add(copy); toolbar.Children.Add(remove);
        DockPanel.SetDock(toolbar, Dock.Top); root.Children.Add(toolbar);
        var grid = new DataGrid { ItemsSource = _waypoints, MinHeight = 360 };
        grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        grid.Columns.Add(new DataGridTextColumn { Header = "Dimension", Binding = new System.Windows.Data.Binding("Dimension"), Width = 140 });
        grid.Columns.Add(new DataGridTextColumn { Header = "X", Binding = new System.Windows.Data.Binding("X"), Width = 90 });
        grid.Columns.Add(new DataGridTextColumn { Header = "Y", Binding = new System.Windows.Data.Binding("Y"), Width = 90 });
        grid.Columns.Add(new DataGridTextColumn { Header = "Z", Binding = new System.Windows.Data.Binding("Z"), Width = 90 });
        root.Children.Add(grid);
        return root;
    }

    private UIElement BuildOverlayPage()
    {
        var root = new StackPanel();
        root.Children.Add(InfoPanel("Desktop overlay preview", "This optional always-on-top mini-window shows only the connection state detected by this app. It does not draw ESP or inspect the game scene."));
        var open = Accent(_overlay == null ? "Show floating overlay" : "Bring overlay to front");
        open.HorizontalAlignment = HorizontalAlignment.Left; open.Margin = new Thickness(0, 12, 0, 0);
        open.Click += (_, _) =>
        {
            if (_overlay == null || !_overlay.IsVisible)
            {
                _overlay = new OverlayWindow(() => _game.DisplayStatus);
                _overlay.Closed += (_, _) => _overlay = null;
                _overlay.Show();
            }
            else _overlay.Activate();
        };
        root.Children.Add(open);
        return root;
    }

    private UIElement BuildLocalLibraryPage(string title, string folderName)
    {
        var root = new StackPanel();
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "MinecraftServerHub", folderName);
        Directory.CreateDirectory(folder);
        var panel = MakePanel(title + " · Local folder", "Manage your own files locally. Online catalog and uploads need a hosted backend, which is not configured in this build.");
        var path = new TextBlock { Text = folder, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 14, 0, 12) };
        var open = Accent("Open folder"); open.HorizontalAlignment = HorizontalAlignment.Left;
        open.Click += (_, _) => OpenInExplorer(folder);
        var row = new StackPanel(); row.Children.Add(path); row.Children.Add(open); AddPanelBody(panel, row); root.Children.Add(panel);
        return root;
    }

    private UIElement BuildProfilesPage()
    {
        var root = new StackPanel();
        root.Children.Add(InfoPanel("Local profile support", "This preview stores one local server list, settings set and waypoint collection. Separate named profiles and cloud sync are planned for a later release."));
        var button = new Button { Content = "Open application data folder", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
        button.Click += (_, _) => OpenInExplorer(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MinecraftServerHub"));
        root.Children.Add(button);
        return root;
    }

    private UIElement BuildSettingsPage()
    {
        var root = new StackPanel();
        var panel = MakePanel("Monitoring settings", "These preferences are saved on this PC.");
        var stack = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        stack.Children.Add(new TextBlock { Text = "Automatic monitor interval", Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 0, 0, 6) });
        var interval = new ComboBox { Width = 180, HorizontalAlignment = HorizontalAlignment.Left, ItemsSource = new[] { "30 seconds", "60 seconds", "120 seconds", "300 seconds" }, SelectedItem = $"{_settings.MonitorIntervalSeconds} seconds" };
        stack.Children.Add(interval);
        var auto = new CheckBox { Content = "Start automatic monitoring when the app opens", IsChecked = _settings.AutoMonitor, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 14, 0, 0) };
        stack.Children.Add(auto);
        var save = Accent("Save settings"); save.HorizontalAlignment = HorizontalAlignment.Left; save.Margin = new Thickness(0, 16, 0, 0);
        save.Click += (_, _) =>
        {
            var digits = new string((interval.SelectedItem?.ToString() ?? "60 seconds").Where(char.IsDigit).ToArray());
            _settings.MonitorIntervalSeconds = int.TryParse(digits, out var seconds) ? seconds : 60;
            _settings.AutoMonitor = auto.IsChecked == true;
            _settingsStore.Save(_settings);
            ApplyMonitorSettings();
            FooterStatus.Text = "Settings saved";
            MessageBox.Show(this, "Settings saved.", "Minecraft Server Hub", MessageBoxButton.OK, MessageBoxImage.Information);
        };
        stack.Children.Add(save);
        AddPanelBody(panel, stack); root.Children.Add(panel);
        root.Children.Add(InfoPanel("Data storage", "Servers, waypoints and settings are stored as JSON under %AppData%\\MinecraftServerHub. No account or cloud connection is required."));
        return root;
    }

    private UIElement BuildConnectorNotice(string title, string message)
    {
        var root = new StackPanel();
        root.Children.Add(InfoPanel(title, message));
        return root;
    }

    private static void AddPanelBody(Border panel, UIElement body)
    {
        if (panel.Child is StackPanel stack) stack.Children.Add(body);
        else panel.Child = body;
    }

    private Border CreateStatCard(string label, string value, string hint)
    {
        var card = new Border { Background = (Brush)FindResource("PanelBrush"), BorderBrush = new SolidColorBrush(Color.FromRgb(39, 56, 81)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(18), Margin = new Thickness(0, 0, 12, 0) };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = label, FontSize = 10, Foreground = (Brush)FindResource("MutedBrush"), FontWeight = FontWeights.SemiBold });
        stack.Children.Add(new TextBlock { Text = value, FontSize = 25, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 3) });
        stack.Children.Add(new TextBlock { Text = hint, FontSize = 11, Foreground = (Brush)FindResource("MutedBrush"), TextWrapping = TextWrapping.Wrap });
        card.Child = stack; return card;
    }

    private Border MakePanel(string title, string subtitle)
    {
        var border = new Border { Background = (Brush)FindResource("PanelBrush"), BorderBrush = new SolidColorBrush(Color.FromRgb(39, 56, 81)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(18), Margin = new Thickness(0, 0, 12, 14) };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold });
        stack.Children.Add(new TextBlock { Text = subtitle, FontSize = 11, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap });
        border.Child = stack; return border;
    }

    private Border InfoPanel(string title, string message)
    {
        var panel = MakePanel(title, message);
        panel.Margin = new Thickness(0, 0, 0, 14);
        return panel;
    }

    private UIElement WrapPanelContent(Border panel, UIElement content)
    {
        if (panel.Child is StackPanel stack) stack.Children.Add(content);
        return panel;
    }

    private Button QuickButton(string text, string page)
    {
        var button = new Button { Content = text + "   →", HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8), Padding = new Thickness(12, 12, 12, 12) };
        button.Click += (_, _) => ShowPage(page); return button;
    }

    private StackPanel DetailRow(string label, string value)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        row.Children.Add(new TextBlock { Text = label, Width = 125, Foreground = (Brush)FindResource("MutedBrush"), FontSize = 12 });
        row.Children.Add(new TextBlock { Text = value, Foreground = (Brush)FindResource("TextBrush"), FontSize = 12, TextWrapping = TextWrapping.Wrap });
        return row;
    }

    private Button Accent(string text) => new() { Content = text, Style = (Style)FindResource("AccentButton") };

    private async Task RefreshGameStatusAsync()
    {
        var previous = _game;
        _game = await _gameDetector.DetectAsync();
        GameStatusText.Text = _game.DisplayStatus;
        GameStatusDot.Fill = _game.IsRunning ? new SolidColorBrush(Color.FromRgb(34, 197, 94)) : new SolidColorBrush(Color.FromRgb(100, 116, 139));
        if (_currentPage == "Dashboard" && (previous.IsRunning != _game.IsRunning || previous.ProcessId != _game.ProcessId)) ShowPage("Dashboard");
        if (_overlay is { IsVisible: true }) _overlay.RefreshStatus();
    }

    private async Task RefreshAllServersAsync(bool showMessage)
    {
        if (_isRefreshing) return;
        if (_servers.Count == 0)
        {
            if (showMessage) MessageBox.Show(this, "Add a server first.", "Server Monitor", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        _isRefreshing = true;
        FooterStatus.Text = "Checking servers…";
        try
        {
            using var gate = new SemaphoreSlim(5);
            var tasks = _servers.ToList().Select(async server =>
            {
                await gate.WaitAsync();
                try
                {
                    var result = await _pinger.PingAsync(server);
                    await Dispatcher.InvokeAsync(() =>
                    {
                        var index = -1;
                        for (var i = 0; i < _servers.Count; i++) if (_servers[i].Id == result.Id) { index = i; break; }
                        if (index >= 0) _servers[index] = result;
                    });
                }
                finally { gate.Release(); }
            });
            await Task.WhenAll(tasks);
            SaveServers();
            FooterStatus.Text = "Last checked " + DateTime.Now.ToString("HH:mm:ss");
            if (_currentPage == "Dashboard") ShowPage("Dashboard");
            if (showMessage) MessageBox.Show(this, "Server checks completed.", "Server Monitor", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            FooterStatus.Text = "Server check failed";
            if (showMessage) MessageBox.Show(this, ex.Message, "Server Monitor", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally { _isRefreshing = false; }
    }

    private void AddServer()
    {
        var dialog = new ServerEditorWindow { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        _servers.Add(dialog.Result);
        SaveServers();
    }

    private void EditSelectedServer()
    {
        if (!TryGetFirstDataGrid(out var grid) || grid.SelectedItem is not ServerEntry selected)
        {
            MessageBox.Show(this, "Select a server row first.", "Server Browser", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new ServerEditorWindow(selected) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        var index = _servers.IndexOf(selected);
        if (index >= 0) _servers[index] = dialog.Result;
        SaveServers();
        ShowPage("Server Browser");
    }

    private void DeleteSelectedServer()
    {
        if (!TryGetFirstDataGrid(out var grid) || grid.SelectedItem is not ServerEntry selected)
        {
            MessageBox.Show(this, "Select a server row first.", "Server Browser", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (MessageBox.Show(this, $"Remove {selected.Name}?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        _servers.Remove(selected);
        SaveServers();
    }

    private void AddWaypoint()
    {
        var dialog = new WaypointEditorWindow { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result == null) return;
        _waypoints.Add(dialog.Result);
        SaveWaypoints();
    }

    private void CopySelectedWaypoint()
    {
        if (!TryGetFirstDataGrid(out var grid) || grid.SelectedItem is not Waypoint selected)
        {
            MessageBox.Show(this, "Select a waypoint first.", "Coordinates", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Clipboard.SetText($"{selected.X} {selected.Y} {selected.Z}");
        FooterStatus.Text = "Coordinates copied";
    }

    private void RemoveSelectedWaypoint()
    {
        if (!TryGetFirstDataGrid(out var grid) || grid.SelectedItem is not Waypoint selected)
        {
            MessageBox.Show(this, "Select a waypoint first.", "Coordinates", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _waypoints.Remove(selected);
        SaveWaypoints();
    }

    private bool TryGetFirstDataGrid(out DataGrid grid)
    {
        if (ContentHost.Children.Count > 0 && ContentHost.Children[0] is DockPanel dock)
        {
            foreach (UIElement child in dock.Children)
            {
                if (child is DataGrid found)
                {
                    grid = found;
                    return true;
                }
            }
        }

        grid = null!;
        return false;
    }

    private void ApplyMonitorSettings()
    {
        _monitorTimer.Stop();
        _monitorTimer.Interval = TimeSpan.FromSeconds(Math.Clamp(_settings.MonitorIntervalSeconds, 10, 3600));
        if (_settings.AutoMonitor) _monitorTimer.Start();
    }

    private void SaveServers() => _serverStore.Save(_servers.ToList());
    private void SaveWaypoints() => _waypointStore.Save(_waypoints.ToList());
    private void SaveAll() { SaveServers(); SaveWaypoints(); _settingsStore.Save(_settings); }

    private static void OpenInExplorer(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
    }
}
