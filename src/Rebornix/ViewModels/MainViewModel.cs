using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rebornix.Helpers;
using Rebornix.Models;
using Rebornix.Services;

namespace Rebornix.ViewModels;

/// <summary>
/// Sol menü öğesi. <paramref name="Section"/> menüde üstünde gösterilen grup başlığıdır
/// ("Formattan önce", "Araçlar"...); ana sayfanın başlığı yoktur.
/// </summary>
public sealed record NavItem(string Key, string Title, string Glyph, string? Section = null);

public sealed partial class MainViewModel : ObservableObject
{
    private readonly Dictionary<string, object> _pages;

    public MainViewModel(AppServices app)
    {
        App = app;
        Drivers = new DriversViewModel(app);
        Wifi = new WifiViewModel(app);
        WinSettings = new WindowsSettingsViewModel(app);
        Backup = new BackupViewModel(app, Drivers, Wifi, WinSettings);
        Restore = new RestoreViewModel(app);
        Catalog = new CatalogViewModel(app);
        Onboarding = new OnboardingViewModel(app, Navigate);
        Welcome = new WelcomeViewModel(app, Onboarding.Open);
        Appearance = new AppearanceViewModel(app, () => SelectedNav?.Key, () => Welcome.IsOpen);
        Welcome.Appearance = Appearance;
        Settings = new SettingsViewModel(app, Onboarding.Open, Welcome.Open, Appearance);
        Logs = new LogsViewModel();
        Home = new HomeViewModel(app, Navigate, Onboarding.Open);

        _pages = new Dictionary<string, object>
        {
            ["home"] = Home, ["backup"] = Backup, ["restore"] = Restore, ["catalog"] = Catalog,
            ["drivers"] = Drivers, ["wifi"] = Wifi, ["winsettings"] = WinSettings,
            ["settings"] = Settings, ["logs"] = Logs
        };

        string before = Loc.Get("Nav_SectionBefore"), after = Loc.Get("Nav_SectionAfter"),
            tools = Loc.Get("Nav_SectionTools"), appSection = Loc.Get("Nav_SectionApp");
        NavItems =
        [
            new("home", Loc.Get("Nav_Home"), "\uE80F"),
            new("backup", Loc.Get("Nav_Backup"), "\uE74E", before),
            new("restore", Loc.Get("Nav_Restore"), "\uE777", after),
            new("catalog", Loc.Get("Nav_Catalog"), "\uE71D", after),
            new("drivers", Loc.Get("Nav_Drivers"), "\uE964", tools),
            new("wifi", Loc.Get("Nav_Wifi"), "\uE701", tools),
            new("winsettings", Loc.Get("Nav_WinSettings"), "\uE771", tools),
            new("settings", Loc.Get("Nav_Settings"), "\uE713", appSection),
            new("logs", Loc.Get("Nav_Logs"), "\uE9D9", appSection)
        ];
        _selectedNav = NavItems[0];
        _currentPage = Home;

        app.Settings.Changed += () => OnPropertyChanged(nameof(IsDryRun));
        Log.EntryAdded += e => LastLog = e;
    }

    public AppServices App { get; }
    public OperationService Operation => App.Operation;
    public HomeViewModel Home { get; }
    public BackupViewModel Backup { get; }
    public RestoreViewModel Restore { get; }
    public CatalogViewModel Catalog { get; }
    public DriversViewModel Drivers { get; }
    public WifiViewModel Wifi { get; }
    public WindowsSettingsViewModel WinSettings { get; }
    public SettingsViewModel Settings { get; }
    public LogsViewModel Logs { get; }
    public OnboardingViewModel Onboarding { get; }
    public WelcomeViewModel Welcome { get; }
    public AppearanceViewModel Appearance { get; }

    public IReadOnlyList<NavItem> NavItems { get; }
    public ObservableCollection<LogEntry> LogEntries => Log.Entries;
    public bool IsDryRun => App.DryRun;
    [ObservableProperty] private bool _isAdmin = Elevation.IsAdmin;

    [ObservableProperty] private NavItem _selectedNav;
    [ObservableProperty] private object _currentPage;
    [ObservableProperty] private bool _isLogPanelOpen = true;
    [ObservableProperty] private LogEntry? _lastLog;

    partial void OnSelectedNavChanged(NavItem value)
    {
        if (value is not null && _pages.TryGetValue(value.Key, out var page))
        {
            CurrentPage = page;
            if (page is IPageActivated a) a.OnActivated();
        }
    }

    public void Navigate(string key)
    {
        var item = NavItems.FirstOrDefault(n => n.Key == key);
        if (item is not null) SelectedNav = item;
    }

    [RelayCommand]
    private void ToggleLogPanel() => IsLogPanelOpen = !IsLogPanelOpen;
}

/// <summary>Sayfa ilk açıldığında (veya her açılışta) bir şey yüklemek isteyen sayfalar.</summary>
public interface IPageActivated
{
    void OnActivated();
}
