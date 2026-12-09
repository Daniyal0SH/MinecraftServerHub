using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using MinecraftServerHub.Models;
using MinecraftServerHub.Services;
using MinecraftServerHub.Views;

namespace MinecraftServerHub;

public partial class MainWindow : Window
{
    private readonly LocalStore _store = new();
    private readonly MinecraftServerPinger _pinger = new();
    private readonly ObservableCollection<ServerEntry> _servers = new();
    private readonly ObservableCollection<ResourceEntry> _resources = new();
    private readonly DispatcherTimer _monitorTimer = new();
    private readonly DispatcherTimer _directoryTimer = new();
    private readonly DispatcherTimer _toastTimer = new();
    private AppSettings _settings;
    private CentralApiClient _api;
    private string _currentPage = "Dashboard";
    private string _resourceType = "schematic";
    private DataGrid? _serverGrid;
    private DataGrid? _resourceGrid;
    private TextBlock? _serverDetails;
    private bool _ready;
    private bool _isRefreshing;
    private bool _isLoadingResources;

    public MainWindow()
    {
        InitializeComponent();
        _settings = _store.LoadSettings();
        _api = new CentralApiClient(_settings.ApiBaseUrl, _settings.AccessToken);
        foreach (var server in _store.LoadServers()) _servers.Add(server);

        _monitorTimer.Tick += async (_, _) => await RefreshServersAsync(false, false);
        _directoryTimer.Interval = TimeSpan.FromMinutes(5);
        _directoryTimer.Tick += async (_, _) => await RefreshServersAsync(false, true);
        _toastTimer.Interval = TimeSpan.FromSeconds(4);
        _toastTimer.Tick += (_, _) => { ToastBox.Visibility = Visibility.Collapsed; _toastTimer.Stop(); };

        BuildNavigation();
        _ready = true;
        ApplyLanguage();
        ShowPage("Dashboard");
        ApplyMonitorInterval();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateApiStatus(false);
        _directoryTimer.Start();
        await RefreshServersAsync(false, true);
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _store.SaveServers(_servers);
        _store.SaveSettings(_settings);
        _api.Dispose();
    }

    private string T(string key) => LocalizationService.T(key, _settings.Language);

    private void BuildNavigation()
    {
        NavigationPanel.Children.Clear();
        var items = new (string Page, string Key, string Icon)[]
        {
            ("Dashboard", "dashboard", "\uE80F"),
            ("Servers", "servers", "\uE774"),
            ("Library", "library", "\uE8F1"),
            ("Settings", "settings", "\uE713")
        };

        foreach (var item in items)
        {
            var button = new Button
            {
                Tag = item.Page,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 3, 0, 3),
                Padding = new Thickness(12, 12, 12, 12),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(new TextBlock { Text = item.Icon, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 16, Foreground = new SolidColorBrush(Color.FromRgb(119, 178, 220)), Width = 27, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new TextBlock { Text = T(item.Key), FontSize = 13, VerticalAlignment = VerticalAlignment.Center });
            button.Content = row;
            button.Click += (_, _) => ShowPage(item.Page);
            NavigationPanel.Children.Add(button);
        }
    }

    private void ApplyLanguage()
    {
        RootGrid.FlowDirection = _settings.Language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var selected = LanguageBox.Items.OfType<ComboBoxItem>().FirstOrDefault(x => string.Equals(x.Tag?.ToString(), _settings.Language, StringComparison.Ordinal));
        if (selected != null) LanguageBox.SelectedItem = selected;
        HeaderRefreshText.Text = T("refresh");
        FooterLeft.Text = T("footer");
        BuildNavigation();
        ShowPage(_currentPage);
    }

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_ready || LanguageBox.SelectedItem is not ComboBoxItem item || item.Tag is not string language) return;
        if (_settings.Language == language) return;
        _settings.Language = language;
        _store.SaveSettings(_settings);
        ApplyLanguage();
    }

    private void ShowPage(string page)
    {
        _currentPage = page;
        PageTitle.Text = T(page.ToLowerInvariant());
        PageSubtitle.Text = T(page switch { "Dashboard" => "dashboardSub", "Servers" => "serversSub", "Library" => "librarySub", _ => "settingsSub" });
        foreach (var child in NavigationPanel.Children.OfType<Button>())
        {
            var active = Equals(child.Tag, page);
            child.Background = active ? new SolidColorBrush(Color.FromRgb(25, 55, 88)) : Brushes.Transparent;
            child.BorderBrush = active ? new SolidColorBrush(Color.FromRgb(22, 138, 186)) : Brushes.Transparent;
        }

        ContentHost.Children.Clear();
        _serverGrid = null;
        _resourceGrid = null;
        _serverDetails = null;
        switch (page)
        {
            case "Dashboard": ContentHost.Children.Add(BuildDashboard()); break;
            case "Servers": ContentHost.Children.Add(BuildServersPage()); break;
            case "Library": ContentHost.Children.Add(BuildLibraryPage()); _ = LoadResourcesAsync(); break;
            case "Settings": ContentHost.Children.Add(BuildSettingsPage()); break;
            default: ContentHost.Children.Add(BuildDashboard()); break;
        }
    }

    private UIElement BuildDashboard()
    {
        var root = new StackPanel { Margin = new Thickness(0, 7, 0, 20) };
        var hero = new Border { Background = new LinearGradientBrush(Color.FromRgb(16, 45, 78), Color.FromRgb(11, 25, 45), 0), BorderBrush = new SolidColorBrush(Color.FromRgb(36, 84, 124)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(22), Margin = new Thickness(0, 0, 0, 17) };
        var heroGrid = new Grid();
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        var welcome = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        welcome.Children.Add(new TextBlock { Text = T("dashboard"), FontSize = 25, FontWeight = FontWeights.SemiBold });
        welcome.Children.Add(new TextBlock { Text = T("centralNote"), FontSize = 12, Foreground = (Brush)FindResource("MutedBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0), MaxWidth = 730 });
        welcome.Children.Add(new Button { Content = T("servers") + "  →", Style = (Style)FindResource("AccentButton"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 16, 0, 0), Padding = new Thickness(18, 9, 18, 9), Tag = "Servers" });
        ((Button)welcome.Children[^1]).Click += (_, _) => ShowPage("Servers");
        Grid.SetColumn(welcome, 0);
        heroGrid.Children.Add(welcome);
        var mark = new Border { Background = new SolidColorBrush(Color.FromArgb(35, 18, 185, 232)), CornerRadius = new CornerRadius(16), Padding = new Thickness(10), VerticalAlignment = VerticalAlignment.Center };
        mark.Child = new Image { Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/AppIcon.png", UriKind.Absolute)), Width = 120, Height = 120, Stretch = Stretch.Uniform };
        Grid.SetColumn(mark, 1);
        heroGrid.Children.Add(mark);
        hero.Child = heroGrid;
        root.Children.Add(hero);

        var stats = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 17) };
        stats.Children.Add(StatCard(T("totalServers"), _servers.Count.ToString(), "\uE774"));
        stats.Children.Add(StatCard(T("onlineServers"), _servers.Count(x => x.IsOnline).ToString(), "\uE73E"));
        var lowest = _servers.Where(x => x.IsOnline && x.LatencyMs.HasValue).Select(x => x.LatencyMs!.Value).DefaultIfEmpty(-1).Min();
        stats.Children.Add(StatCard(T("lowestPing"), lowest >= 0 ? $"{lowest} ms" : "—", "\uE895"));
        root.Children.Add(stats);

        var panel = MakePanel(T("servers"), T("sortHint"));
        var list = CreateServerGrid(270);
        list.ItemsSource = _servers;
        PanelBody(panel).Children.Add(list);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
        var viewAll = MakeButton(T("servers"), "Servers");
        actions.Children.Add(viewAll);
        PanelBody(panel).Children.Add(actions);
        root.Children.Add(panel);
        root.Children.Add(InfoCard(T("joinNote")));
        return root;
    }

    private UIElement BuildServersPage()
    {
        var root = new StackPanel { Margin = new Thickness(0, 7, 0, 20) };
        var intro = MakePanel(T("directory"), T("centralNote"));
        var toolbar = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 13, 0, 10) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        var add = MakeButton("＋  " + T("addServer"), null, true);
        add.Click += (_, _) => AddServer();
        buttons.Children.Add(add);
        var join = MakeButton("▶  " + T("join"));
        join.Margin = new Thickness(8, 0, 0, 0);
        join.Click += (_, _) => JoinSelectedServer();
        buttons.Children.Add(join);
        DockPanel.SetDock(buttons, Dock.Right);
        toolbar.Children.Add(buttons);
        var search = new TextBox { Width = 260, Height = 37, VerticalContentAlignment = VerticalAlignment.Center, ToolTip = T("search") };
        search.TextChanged += (_, _) => FilterServerGrid(search.Text);
        toolbar.Children.Add(search);
        PanelBody(intro).Children.Add(toolbar);

        _serverGrid = CreateServerGrid(430);
        _serverGrid.ItemsSource = _servers;
        _serverGrid.SelectionChanged += (_, _) => UpdateSelectedServerDetails();
        PanelBody(intro).Children.Add(_serverGrid);
        var detailsCard = MakePanel(T("server") + " · " + T("status"), T("sortHint"));
        _serverDetails = new TextBlock { Text = T("noServers"), TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 10, 0, 0) };
        PanelBody(detailsCard).Children.Add(_serverDetails);
        root.Children.Add(intro);
        root.Children.Add(detailsCard);
        root.Children.Add(InfoCard(T("joinNote")));
        return root;
    }

    private UIElement BuildLibraryPage()
    {
        var root = new StackPanel { Margin = new Thickness(0, 7, 0, 20) };
        var panel = MakePanel(T("library"), T("librarySub"));
        var toolbar = new DockPanel { Margin = new Thickness(0, 13, 0, 12) };
        var add = MakeButton("＋  " + T("addResource"), null, true);
        add.Click += async (_, _) => await AddResourceAsync();
        DockPanel.SetDock(add, Dock.Right);
        toolbar.Children.Add(add);
        var download = MakeButton("↓  " + T("download"));
        download.Margin = new Thickness(0, 0, 8, 0);
        download.Click += async (_, _) => await DownloadSelectedResourceAsync();
        DockPanel.SetDock(download, Dock.Right);
        toolbar.Children.Add(download);
        var category = new ComboBox { Width = 180, Height = 36, Margin = new Thickness(0, 0, 10, 0), SelectedValuePath = "Tag" };
        foreach (var type in new[] { "schematic", "resource_pack", "mod", "modpack" })
            category.Items.Add(new ComboBoxItem { Content = LocalizationService.CategoryLabel(type, _settings.Language), Tag = type });
        category.SelectedIndex = Array.IndexOf(new[] { "schematic", "resource_pack", "mod", "modpack" }, _resourceType);
        category.SelectionChanged += async (_, _) =>
        {
            if (category.SelectedItem is ComboBoxItem item && item.Tag is string type)
            {
                _resourceType = type;
                await LoadResourcesAsync();
            }
        };
        toolbar.Children.Add(category);
        var search = new TextBox { Width = 260, Height = 36, VerticalContentAlignment = VerticalAlignment.Center, ToolTip = T("searchLibrary") };
        search.TextChanged += (_, _) => FilterResourceGrid(search.Text);
        toolbar.Children.Add(search);
        PanelBody(panel).Children.Add(toolbar);

        _resourceGrid = new DataGrid { Height = 445, Margin = new Thickness(0, 3, 0, 0), SelectionMode = DataGridSelectionMode.Single };
        AddColumn(_resourceGrid, T("title"), "Title", 1.5);
        AddColumn(_resourceGrid, T("type"), "TypeDisplay", 0.8);
        AddColumn(_resourceGrid, T("author"), "Author", 0.9);
        AddColumn(_resourceGrid, T("gameVersion"), "Version", 0.8);
        AddColumn(_resourceGrid, T("file"), "FileName", 1.2);
        _resourceGrid.ItemsSource = _resources;
        PanelBody(panel).Children.Add(_resourceGrid);
        root.Children.Add(panel);
        return root;
    }

    private UIElement BuildSettingsPage()
    {
        var root = new StackPanel { Margin = new Thickness(0, 7, 0, 20) };
        var apiPanel = MakePanel(T("directory"), T("apiHint"));
        var apiUrl = Field(T("apiUrl"), _settings.ApiBaseUrl, out var apiText);
        apiText.Text = _settings.ApiBaseUrl;
        PanelBody(apiPanel).Children.Add(apiUrl);
        var intervalPanel = Field(T("interval"), _settings.MonitorIntervalSeconds.ToString(), out var intervalText);
        intervalPanel.Margin = new Thickness(0, 0, 0, 12);
        PanelBody(apiPanel).Children.Add(intervalPanel);
        var save = MakeButton(T("save"), null, true);
        save.Click += (_, _) =>
        {
            _settings.ApiBaseUrl = apiText.Text.Trim();
            if (int.TryParse(intervalText.Text, out var seconds)) _settings.MonitorIntervalSeconds = Math.Clamp(seconds, 15, 3600);
            _api.Configure(_settings.ApiBaseUrl, _settings.AccessToken);
            _store.SaveSettings(_settings);
            ApplyMonitorInterval();
            UpdateApiStatus(false);
            ShowToast(T("settingsSaved"));
            _ = RefreshServersAsync(false, true);
        };
        PanelBody(apiPanel).Children.Add(save);
        root.Children.Add(apiPanel);

        var accountPanel = MakePanel(T("login"), T("accountSubtitle"));
        var email = Field(T("email"), _settings.UserEmail, out var emailText);
        PanelBody(accountPanel).Children.Add(email);
        var passwordPanel = new Border { Background = Brushes.Transparent, Margin = new Thickness(0, 10, 0, 12) };
        var passwordStack = new StackPanel();
        passwordStack.Children.Add(new TextBlock { Text = T("password"), FontSize = 11, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 0, 0, 6) });
        var passwordText = new PasswordBox { Height = 37, MaxWidth = 650, Padding = new Thickness(10, 8, 10, 8), Background = new SolidColorBrush(Color.FromRgb(11, 23, 41)), Foreground = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(42, 64, 93)) };
        passwordStack.Children.Add(passwordText);
        passwordPanel.Child = passwordStack;
        PanelBody(accountPanel).Children.Add(passwordPanel);
        var authButtons = new StackPanel { Orientation = Orientation.Horizontal };
        var login = MakeButton(T("login"), null, true);
        login.Click += async (_, _) => await AuthenticateAsync(emailText.Text, passwordText.Password, false);
        authButtons.Children.Add(login);
        var register = MakeButton(T("register"));
        register.Margin = new Thickness(8, 0, 0, 0);
        register.Click += async (_, _) => await AuthenticateAsync(emailText.Text, passwordText.Password, true);
        authButtons.Children.Add(register);
        var logout = MakeButton(T("logout"));
        logout.Margin = new Thickness(8, 0, 0, 0);
        logout.Click += (_, _) =>
        {
            _settings.AccessToken = "";
            _settings.UserEmail = "";
            _store.SaveSettings(_settings);
            _api.Configure(_settings.ApiBaseUrl, "");
            emailText.Text = "";
            ShowToast(T("ready"));
        };
        authButtons.Children.Add(logout);
        PanelBody(accountPanel).Children.Add(authButtons);
        if (!string.IsNullOrWhiteSpace(_settings.UserEmail)) PanelBody(accountPanel).Children.Add(new TextBlock { Text = "Signed in: " + _settings.UserEmail, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 12, 0, 0), FontSize = 11 });
        root.Children.Add(accountPanel);

        root.Children.Add(InfoCard(T("dbSecurityNote")));
        return root;
    }

    private DataGrid CreateServerGrid(double height)
    {
        var grid = new DataGrid { Height = height, Margin = new Thickness(0, 2, 0, 0), SelectionMode = DataGridSelectionMode.Single };
        AddColumn(grid, T("server"), "Name", 1.15);
        AddColumn(grid, T("address"), "Address", 1.2);
        AddColumn(grid, T("status"), "StatusLabel", 0.7);
        AddColumn(grid, T("ping"), "PingText", 0.65);
        AddColumn(grid, T("players"), "PlayersText", 0.65);
        AddColumn(grid, T("version"), "Version", 0.8);
        return grid;
    }

    private static void AddColumn(DataGrid grid, string header, string path, double star)
        => grid.Columns.Add(new DataGridTextColumn { Header = header, Binding = new System.Windows.Data.Binding(path), Width = new DataGridLength(star, DataGridLengthUnitType.Star) });

    private Border StatCard(string label, string value, string glyph)
    {
        var card = new Border { Background = (Brush)FindResource("PanelBrush"), BorderBrush = new SolidColorBrush(Color.FromRgb(37, 59, 87)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(13), Padding = new Thickness(17), Margin = new Thickness(0, 0, 12, 0) };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"), Foreground = (Brush)FindResource("AccentBrush"), FontSize = 19 });
        stack.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 9, 0, 0) });
        stack.Children.Add(new TextBlock { Text = value, FontSize = 26, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 0) });
        card.Child = stack;
        return card;
    }

    private static StackPanel PanelBody(Border panel) => (StackPanel)panel.Child;

    private Border MakePanel(string title, string subtitle)
    {
        var border = new Border { Background = (Brush)FindResource("PanelBrush"), BorderBrush = new SolidColorBrush(Color.FromRgb(35, 55, 80)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(18), Margin = new Thickness(0, 0, 0, 15) };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold });
        stack.Children.Add(new TextBlock { Text = subtitle, FontSize = 11, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap });
        border.Child = stack;
        return border;
    }

    private Border InfoCard(string message)
    {
        var card = new Border { Background = new SolidColorBrush(Color.FromRgb(14, 34, 57)), BorderBrush = new SolidColorBrush(Color.FromRgb(32, 79, 116)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11), Padding = new Thickness(15), Margin = new Thickness(0, 0, 0, 14) };
        card.Child = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, Foreground = (Brush)FindResource("MutedBrush"), FontSize = 11 };
        return card;
    }

    private Button MakeButton(string text, string? page = null, bool accent = false)
    {
        var buttonStyle = accent ? (Style)FindResource("AccentButton") : (Style)FindResource(typeof(Button));
        var button = new Button { Content = text, Padding = new Thickness(14, 9, 14, 9), Style = buttonStyle };
        if (page != null) button.Click += (_, _) => ShowPage(page);
        return button;
    }

    private Border Field(string label, string value, out TextBox textBox)
    {
        var panel = new Border { Background = Brushes.Transparent, Margin = new Thickness(0, 10, 0, 12) };
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = (Brush)FindResource("MutedBrush"), Margin = new Thickness(0, 0, 0, 6) });
        textBox = new TextBox { Text = value, Height = 37, VerticalContentAlignment = VerticalAlignment.Center, MaxWidth = 650 };
        stack.Children.Add(textBox);
        panel.Child = stack;
        return panel;
    }

    private void FilterServerGrid(string query)
    {
        if (_serverGrid == null) return;
        var filtered = _servers.Where(s => string.IsNullOrWhiteSpace(query) || s.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || s.Host.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        _serverGrid.ItemsSource = filtered;
    }

    private void FilterResourceGrid(string query)
    {
        if (_resourceGrid == null) return;
        var filtered = _resources.Where(r => string.IsNullOrWhiteSpace(query) || r.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || r.Author.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        _resourceGrid.ItemsSource = filtered;
    }

    private async Task RefreshServersAsync(bool showToast, bool reloadDirectory)
    {
        if (_isRefreshing) return;
        _isRefreshing = true;
        FooterStatus.Text = T("checking");
        try
        {
            var combined = _servers.GroupBy(x => x.Host.ToLowerInvariant() + ":" + x.Port, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            if (_api.IsConfigured && reloadDirectory)
            {
                try
                {
                    var central = await _api.GetServersAsync();
                    foreach (var server in central)
                    {
                        var key = server.Host.ToLowerInvariant() + ":" + server.Port;
                        if (combined.TryGetValue(key, out var local))
                        {
                            server.Id = local.Id;
                            if (string.IsNullOrWhiteSpace(server.Name)) server.Name = local.Name;
                        }
                        combined[key] = server;
                    }
                    ApiStatusDot.Fill = new SolidColorBrush(Color.FromRgb(34, 197, 94));
                    ApiStatusText.Text = T("connected");
                }
                catch
                {
                    UpdateApiStatus(false);
                    if (showToast) ShowToast(T("apiUnavailable"));
                }
            }
            else UpdateApiStatus(false);

            var servers = combined.Values.ToList();
            using var gate = new SemaphoreSlim(8);
            var checks = servers.Select(async server =>
            {
                await gate.WaitAsync();
                try { return await _pinger.PingAsync(server); }
                finally { gate.Release(); }
            });
            var results = await Task.WhenAll(checks);
            var sorted = results.OrderByDescending(x => x.IsOnline)
                .ThenBy(x => x.IsOnline ? x.LatencyMs ?? long.MaxValue : long.MaxValue)
                .ThenByDescending(x => x.OnlinePlayers ?? 0)
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToList();

            _servers.Clear();
            foreach (var server in sorted)
            {
                server.StatusLabel = T(server.IsOnline ? "online" : "offline");
                _servers.Add(server);
            }
            _store.SaveServers(_servers);
            if (_serverGrid != null) _serverGrid.ItemsSource = _servers;
            FooterStatus.Text = DateTime.Now.ToString("HH:mm:ss");
            if (_currentPage == "Dashboard") ShowPage("Dashboard");
            if (showToast) ShowToast(T("refresh") + " ✓");
        }
        catch (Exception ex)
        {
            FooterStatus.Text = T("refreshFailed");
            if (showToast) ShowToast(ex.Message);
        }
        finally { _isRefreshing = false; }
    }

    private async Task LoadResourcesAsync()
    {
        if (_isLoadingResources) return;
        _isLoadingResources = true;
        try
        {
            _resources.Clear();
            if (!_api.IsConfigured)
            {
                ShowToast(T("notConnected"));
                return;
            }
            var items = await _api.GetResourcesAsync(_resourceType);
            foreach (var item in items)
            {
                item.TypeDisplay = LocalizationService.CategoryLabel(item.Type, _settings.Language);
                _resources.Add(item);
            }
            if (_resourceGrid != null) _resourceGrid.ItemsSource = _resources;
            if (_resources.Count == 0) { FooterStatus.Text = T("noResources"); ShowToast(T("noResources")); }
        }
        catch { ShowToast(T("apiUnavailable")); }
        finally { _isLoadingResources = false; }
    }

    private async Task AuthenticateAsync(string email, string password, bool register)
    {
        if (!_api.IsConfigured) { ShowToast(T("notConnected")); return; }
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) { ShowToast(T("enterCredentials")); return; }
        try
        {
            var token = await _api.LoginAsync(email.Trim(), password, register);
            _settings.AccessToken = token;
            _settings.UserEmail = email.Trim();
            _api.Configure(_settings.ApiBaseUrl, token);
            _store.SaveSettings(_settings);
            ShowToast(T("loginOk"));
        }
        catch (Exception ex) { ShowToast(ex.Message); }
    }

    private void AddServer()
    {
        var dialog = new ServerEditorDialog(_settings.Language) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result is not { } server) return;
        if (_servers.Any(x => x.Host.Equals(server.Host, StringComparison.OrdinalIgnoreCase) && x.Port == server.Port))
        {
            ShowToast(T("duplicateServer"));
            return;
        }
        _servers.Add(server);
        _store.SaveServers(_servers);
        if (_api.IsConfigured && _api.HasToken) _ = SubmitServerSuggestionAsync(server);
        _ = RefreshServersAsync(false, false);
        ShowToast(T("serverSaved"));
    }

    private async Task SubmitServerSuggestionAsync(ServerEntry server)
    {
        try { await _api.SubmitServerAsync(server); ShowToast(T("serverSubmitted")); }
        catch (Exception ex) { ShowToast(ex.Message); }
    }

    private void JoinSelectedServer()
    {
        if (_serverGrid?.SelectedItem is not ServerEntry selected)
        {
            ShowToast(T("selectServer"));
            return;
        }
        try
        {
            var opened = JoinServerService.TryOpenLauncherAndCopy(selected);
            ShowToast(opened ? T("copyJoin") : T("directJoinFallback"));
        }
        catch (Exception ex) { ShowToast(ex.Message); }
    }

    private async Task AddResourceAsync()
    {
        if (!_api.IsConfigured) { ShowToast(T("notConnected")); return; }
        if (!_api.HasToken) { ShowToast(T("loginNeeded")); ShowPage("Settings"); return; }
        var dialog = new ResourceUploadDialog(_settings.Language, _resourceType) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Result is not { } result) return;
        try
        {
            FooterStatus.Text = T("uploading");
            await _api.SubmitResourceAsync(result.Title, result.Type, result.Description, result.Version, result.FilePath);
            await LoadResourcesAsync();
            ShowToast(T("uploadOk"));
        }
        catch (Exception ex) { ShowToast(ex.Message); }
        finally { FooterStatus.Text = T("ready"); }
    }

    private async Task DownloadSelectedResourceAsync()
    {
        if (_resourceGrid?.SelectedItem is not ResourceEntry selected)
        {
            ShowToast(T("selectResource"));
            return;
        }
        if (!_api.IsConfigured) { ShowToast(T("notConnected")); return; }
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = string.IsNullOrWhiteSpace(selected.FileName) ? selected.Title : selected.FileName,
            Filter = "All files (*.*)|*.*",
            AddExtension = false
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            FooterStatus.Text = T("download") + "...";
            await _api.DownloadResourceAsync(selected, dialog.FileName);
            ShowToast(T("download") + " ✓");
        }
        catch (Exception ex) { ShowToast(ex.Message); }
        finally { FooterStatus.Text = T("ready"); }
    }

    private void UpdateSelectedServerDetails()
    {
        if (_serverGrid?.SelectedItem is not ServerEntry selected) return;
        FooterStatus.Text = $"{selected.Name}  ·  {selected.Address}  ·  {selected.Status}  ·  {selected.PingText}";
        if (_serverDetails != null)
        {
            var description = string.IsNullOrWhiteSpace(selected.Description) ? selected.Motd : selected.Description + (string.IsNullOrWhiteSpace(selected.Motd) ? "" : "\n" + selected.Motd);
            _serverDetails.Text = $"{selected.Name}\n{selected.Address}\n{T("status")}: {(selected.IsOnline ? T("online") : T("offline"))}    {T("ping")}: {selected.PingText}    {T("players")}: {selected.PlayersText}    {T("version")}: {selected.Version}\n{description}";
        }
    }

    private void UpdateApiStatus(bool connected)
    {
        ApiStatusDot.Fill = new SolidColorBrush(connected ? Color.FromRgb(34, 197, 94) : Color.FromRgb(245, 158, 11));
        ApiStatusText.Text = connected ? T("connected") : (_api.IsConfigured ? T("notConnected") : T("localMode"));
    }

    private void ApplyMonitorInterval()
    {
        _monitorTimer.Stop();
        _monitorTimer.Interval = TimeSpan.FromSeconds(Math.Clamp(_settings.MonitorIntervalSeconds, 15, 3600));
        _monitorTimer.Start();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage == "Library") _ = LoadResourcesAsync();
        else _ = RefreshServersAsync(true, true);
    }

    private void ShowToast(string message)
    {
        ToastText.Text = message;
        ToastBox.Visibility = Visibility.Visible;
        _toastTimer.Stop();
        _toastTimer.Start();
    }
}
