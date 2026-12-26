using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using PathPilot.Core.Models;
using PathPilot.Core.Services;
using PathPilot.Infrastructure;

namespace PathPilot.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly IFileSystemService _fileSystemService;
    private readonly string _homePath;
    private CancellationTokenSource? _loadCancellation;
    private TabState? _activeTab;
    private FileEntry? _selectedEntry;
    private string _searchText = string.Empty;
    private string _statusText = "Готово";
    private bool _isInspectorVisible = true;
    private bool _isDarkTheme;
    private bool _initialized;
    private WorkspaceChoice? _activeWorkspace;

    public MainViewModel(IFileSystemService fileSystemService)
    {
        _fileSystemService = fileSystemService;
        _homePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        Locations = new ObservableCollection<SidebarLocation>(BuildLocations());
        Workspaces = new ObservableCollection<WorkspaceChoice>
        {
            new("Рабочее пространство", "Файлы и недавние места")
        };
        _activeWorkspace = Workspaces[0];

        NewTabCommand = new RelayCommand(_ => CreateTab());
        SelectTabCommand = new RelayCommand(parameter => SelectTab(parameter as TabState));
        CloseTabCommand = new RelayCommand(parameter => CloseTab(parameter as TabState), parameter => Tabs.Count > 1);
        NavigateCommand = new AsyncRelayCommand(
            parameter => NavigateFromSidebarAsync(parameter as SidebarLocation),
            parameter => parameter is SidebarLocation);
        OpenEntryCommand = new AsyncRelayCommand(
            parameter => OpenEntryAsync(parameter as FileEntry),
            parameter => parameter is FileEntry && ActiveTab is not null);
        RefreshCommand = new AsyncRelayCommand(_ => RefreshAsync(), _ => ActiveTab is not null);
        GoBackCommand = new RelayCommand(_ => _ = GoBackAsync(), _ => ActiveTab?.CanGoBack == true);
        GoForwardCommand = new RelayCommand(_ => _ = GoForwardAsync(), _ => ActiveTab?.CanGoForward == true);
        GoUpCommand = new AsyncRelayCommand(_ => GoUpAsync(), _ => ActiveTab is not null);
        ToggleThemeCommand = new RelayCommand(_ => ToggleTheme());
        ToggleInspectorCommand = new RelayCommand(_ => ToggleInspector());
        SelectWorkspaceCommand = new RelayCommand(parameter => SelectWorkspace(parameter as WorkspaceChoice));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler<bool>? ThemeChanged;

    public ObservableCollection<TabState> Tabs { get; } = new();

    public ObservableCollection<FileEntry> VisibleEntries { get; } = new();

    public ObservableCollection<SidebarLocation> Locations { get; }

    public ObservableCollection<WorkspaceChoice> Workspaces { get; }

    public RelayCommand NewTabCommand { get; }

    public RelayCommand SelectTabCommand { get; }

    public RelayCommand CloseTabCommand { get; }

    public AsyncRelayCommand NavigateCommand { get; }

    public AsyncRelayCommand OpenEntryCommand { get; }

    public AsyncRelayCommand RefreshCommand { get; }

    public RelayCommand GoBackCommand { get; }

    public RelayCommand GoForwardCommand { get; }

    public AsyncRelayCommand GoUpCommand { get; }

    public RelayCommand ToggleThemeCommand { get; }

    public RelayCommand ToggleInspectorCommand { get; }

    public RelayCommand SelectWorkspaceCommand { get; }

    public TabState? ActiveTab
    {
        get => _activeTab;
        private set
        {
            if (ReferenceEquals(_activeTab, value))
            {
                return;
            }

            if (_activeTab is not null)
            {
                _activeTab.IsActive = false;
            }

            _activeTab = value;

            if (_activeTab is not null)
            {
                _activeTab.IsActive = true;
            }

            _selectedEntry = null;
            SearchText = string.Empty;
            SyncVisibleEntries();
            NotifyShell();
        }
    }

    public FileEntry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (ReferenceEquals(_selectedEntry, value))
            {
                return;
            }

            _selectedEntry = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedName));
            OnPropertyChanged(nameof(SelectedType));
            OnPropertyChanged(nameof(SelectedLocation));
            OnPropertyChanged(nameof(SelectedModified));
            OnPropertyChanged(nameof(SelectedSize));
            OnPropertyChanged(nameof(SelectedSummary));
            OnPropertyChanged(nameof(InspectorEmptyVisibility));
            OnPropertyChanged(nameof(InspectorDetailsVisibility));
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            var next = value ?? string.Empty;
            if (_searchText == next)
            {
                return;
            }

            _searchText = next;
            OnPropertyChanged();
            SyncVisibleEntries();
        }
    }

    public WorkspaceChoice? ActiveWorkspace
    {
        get => _activeWorkspace;
        set
        {
            if (ReferenceEquals(_activeWorkspace, value))
            {
                return;
            }

            _activeWorkspace = value;
            OnPropertyChanged();
            if (value is not null)
            {
                StatusText = value.Title;
            }
        }
    }

    public string CurrentPath => ActiveTab?.Path ?? _homePath;

    public string BreadcrumbText => CurrentPath.Replace(Path.DirectorySeparatorChar, '›');

    public string StatusText
    {
        get => _statusText;
        private set
        {
            if (_statusText == value)
            {
                return;
            }

            _statusText = value;
            OnPropertyChanged();
        }
    }

    public Visibility LoadingVisibility => ActiveTab?.IsLoading == true ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ErrorVisibility => string.IsNullOrWhiteSpace(ActiveTab?.ErrorMessage)
        ? Visibility.Collapsed
        : Visibility.Visible;

    public Visibility EmptyVisibility => ActiveTab is { IsLoading: false, ErrorMessage: null } && VisibleEntries.Count == 0
        ? Visibility.Visible
        : Visibility.Collapsed;

    public Visibility InspectorVisibility => _isInspectorVisible ? Visibility.Visible : Visibility.Collapsed;

    public Visibility InspectorEmptyVisibility => SelectedEntry is null ? Visibility.Visible : Visibility.Collapsed;

    public Visibility InspectorDetailsVisibility => SelectedEntry is null ? Visibility.Collapsed : Visibility.Visible;

    public string ErrorText => ActiveTab?.ErrorMessage ?? string.Empty;

    public string ThemeButtonLabel => _isDarkTheme ? "Светлая тема" : "Тёмная тема";

    public string ThemeGlyph => _isDarkTheme ? "☼" : "☾";

    public string SelectedName => SelectedEntry?.Name ?? "Ничего не выбрано";

    public string SelectedType => SelectedEntry is null
        ? ""
        : SelectedEntry.IsDirectory ? "Папка" : "Файл";

    public string SelectedLocation => SelectedEntry?.FullPath ?? "";

    public string SelectedModified => SelectedEntry?.LastWriteTimeUtc?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) ?? "";

    public string SelectedSize => SelectedEntry is null
        ? ""
        : SelectedEntry.IsDirectory ? "Размер рассчитывается при открытии" : FormatSize(SelectedEntry.Size);

    public string SelectedSummary => SelectedEntry is null
        ? "Выберите элемент в списке, чтобы увидеть его свойства."
        : SelectedEntry.IsDirectory
            ? "Папка доступна для просмотра. Изменение содержимого отключено в MVP."
            : "Файл доступен для просмотра в списке. Запуск внешних приложений отключён в MVP.";

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        CreateInitialTab();
        await LoadTabAsync(ActiveTab!);
    }

    private IEnumerable<SidebarLocation> BuildLocations()
    {
        var candidates = new[]
        {
            new SidebarLocation("Домой", _homePath, "⌂", "Папка пользователя"),
            new SidebarLocation("Рабочий стол", Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "▦", "Рабочий стол Windows"),
            new SidebarLocation("Документы", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "▤", "Личные документы"),
            new SidebarLocation("Загрузки", Path.Combine(_homePath, "Downloads"), "↓", "Загруженные файлы"),
            new SidebarLocation("Изображения", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "▧", "Изображения"),
            new SidebarLocation("Музыка", Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "♫", "Музыкальные файлы"),
            new SidebarLocation("Видео", Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "▶", "Видеофайлы")
        };

        return candidates
            .Where(location => !string.IsNullOrWhiteSpace(location.Path))
            .GroupBy(location => location.Path, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First());
    }

    private void CreateInitialTab()
    {
        var tab = new TabState(_homePath);
        Tabs.Add(tab);
        ActiveTab = tab;
    }

    private void CreateTab()
    {
        var tab = new TabState(_homePath);
        Tabs.Add(tab);
        ActiveTab = tab;
        _ = LoadTabAsync(tab);
        CloseTabCommand.RaiseCanExecuteChanged();
    }

    private void SelectTab(TabState? tab)
    {
        if (tab is null || !Tabs.Contains(tab))
        {
            return;
        }

        ActiveTab = tab;
        if (tab.Entries.Count == 0 && tab.ErrorMessage is null && !tab.IsLoading)
        {
            _ = LoadTabAsync(tab);
        }
    }

    private void CloseTab(TabState? tab)
    {
        if (tab is null || Tabs.Count <= 1 || !Tabs.Contains(tab))
        {
            return;
        }

        var index = Tabs.IndexOf(tab);
        var wasActive = ReferenceEquals(tab, ActiveTab);
        Tabs.Remove(tab);

        if (wasActive)
        {
            ActiveTab = Tabs[Math.Clamp(index - 1, 0, Tabs.Count - 1)];
        }

        CloseTabCommand.RaiseCanExecuteChanged();
    }

    private async Task NavigateFromSidebarAsync(SidebarLocation? location)
    {
        if (location is not null && ActiveTab is not null)
        {
            await NavigateAsync(ActiveTab, location.Path, addToHistory: true);
        }
    }

    private async Task OpenEntryAsync(FileEntry? entry)
    {
        if (entry is null || ActiveTab is null)
        {
            return;
        }

        if (!entry.IsDirectory)
        {
            StatusText = "Файл выбран. Запуск внешних приложений отключён.";
            return;
        }

        await NavigateAsync(ActiveTab, entry.FullPath, addToHistory: true);
    }

    private async Task RefreshAsync()
    {
        if (ActiveTab is not null)
        {
            await LoadTabAsync(ActiveTab);
        }
    }

    private async Task GoBackAsync()
    {
        if (ActiveTab is null || !ActiveTab.CanGoBack)
        {
            return;
        }

        var previous = ActiveTab.BackStack.Pop();
        ActiveTab.ForwardStack.Push(ActiveTab.Path);
        ActiveTab.SetPath(previous);
        ActiveTab.NotifyHistoryChanged();
        await LoadTabAsync(ActiveTab);
    }

    private async Task GoForwardAsync()
    {
        if (ActiveTab is null || !ActiveTab.CanGoForward)
        {
            return;
        }

        var next = ActiveTab.ForwardStack.Pop();
        ActiveTab.BackStack.Push(ActiveTab.Path);
        ActiveTab.SetPath(next);
        ActiveTab.NotifyHistoryChanged();
        await LoadTabAsync(ActiveTab);
    }

    private async Task GoUpAsync()
    {
        if (ActiveTab is null)
        {
            return;
        }

        var parent = Directory.GetParent(ActiveTab.Path)?.FullName;
        if (!string.IsNullOrWhiteSpace(parent))
        {
            await NavigateAsync(ActiveTab, parent, addToHistory: true);
        }
    }

    private async Task NavigateAsync(TabState tab, string path, bool addToHistory)
    {
        var normalizedPath = Path.GetFullPath(path);
        if (!Directory.Exists(normalizedPath))
        {
            tab.ErrorMessage = "Папка недоступна или была перемещена.";
            NotifyShell();
            return;
        }

        if (addToHistory && !string.Equals(tab.Path, normalizedPath, StringComparison.OrdinalIgnoreCase))
        {
            tab.BackStack.Push(tab.Path);
            tab.ForwardStack.Clear();
        }

        tab.SetPath(normalizedPath);
        tab.ErrorMessage = null;
        tab.NotifyHistoryChanged();
        SelectedEntry = null;
        await LoadTabAsync(tab);
    }

    private async Task LoadTabAsync(TabState tab)
    {
        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
        _loadCancellation = new CancellationTokenSource();
        var cancellationToken = _loadCancellation.Token;

        tab.IsLoading = true;
        tab.ErrorMessage = null;
        NotifyShell();

        try
        {
            var entries = await _fileSystemService.ListDirectoryAsync(tab.Path, cancellationToken);
            tab.Entries.Clear();
            foreach (var entry in entries)
            {
                tab.Entries.Add(entry);
            }

            if (ReferenceEquals(tab, ActiveTab))
            {
                StatusText = $"{entries.Count} объектов";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (UnauthorizedAccessException)
        {
            tab.ErrorMessage = "Нет разрешения на чтение этой папки.";
            StatusText = "Доступ ограничен";
        }
        catch (DirectoryNotFoundException)
        {
            tab.ErrorMessage = "Папка не найдена. Выберите другое расположение.";
            StatusText = "Папка не найдена";
        }
        catch (IOException)
        {
            tab.ErrorMessage = "Windows не смогла прочитать содержимое папки.";
            StatusText = "Ошибка чтения";
        }
        finally
        {
            tab.IsLoading = false;

            if (ReferenceEquals(tab, ActiveTab))
            {
                SyncVisibleEntries();
                NotifyShell();
            }
        }
    }

    private void SyncVisibleEntries()
    {
        VisibleEntries.Clear();
        var entries = ActiveTab?.Entries ?? [];
        var query = SearchText.Trim();

        foreach (var entry in entries)
        {
            if (query.Length == 0 || entry.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            {
                VisibleEntries.Add(entry);
            }
        }

        if (ActiveTab is not null && !ActiveTab.IsLoading && ActiveTab.ErrorMessage is null)
        {
            StatusText = query.Length == 0
                ? $"{VisibleEntries.Count} объектов"
                : $"{VisibleEntries.Count} результатов";
        }

        OnPropertyChanged(nameof(EmptyVisibility));
    }

    private void ToggleTheme()
    {
        SetTheme(!_isDarkTheme);
    }

    public void SetTheme(bool isDarkTheme)
    {
        if (_isDarkTheme == isDarkTheme)
        {
            return;
        }

        _isDarkTheme = isDarkTheme;
        OnPropertyChanged(nameof(ThemeButtonLabel));
        OnPropertyChanged(nameof(ThemeGlyph));
        ThemeChanged?.Invoke(this, _isDarkTheme);
    }

    private void ToggleInspector()
    {
        _isInspectorVisible = !_isInspectorVisible;
        OnPropertyChanged(nameof(InspectorVisibility));
    }

    private void SelectWorkspace(WorkspaceChoice? workspace)
    {
        if (workspace is not null)
        {
            ActiveWorkspace = workspace;
        }
    }

    private void NotifyShell()
    {
        OnPropertyChanged(nameof(ActiveTab));
        OnPropertyChanged(nameof(CurrentPath));
        OnPropertyChanged(nameof(BreadcrumbText));
        OnPropertyChanged(nameof(LoadingVisibility));
        OnPropertyChanged(nameof(ErrorVisibility));
        OnPropertyChanged(nameof(ErrorText));
        OnPropertyChanged(nameof(EmptyVisibility));
        GoBackCommand.RaiseCanExecuteChanged();
        GoForwardCommand.RaiseCanExecuteChanged();
        RefreshCommand.RaiseCanExecuteChanged();
        GoUpCommand.RaiseCanExecuteChanged();
        OpenEntryCommand.RaiseCanExecuteChanged();
    }

    private static string FormatSize(long? size)
    {
        if (size is null)
        {
            return "—";
        }

        var value = (double)size.Value;
        var units = new[] { "Б", "КБ", "МБ", "ГБ", "ТБ" };
        var unitIndex = 0;

        while (value >= 1024 && unitIndex < units.Length - 1)
        {
            value /= 1024;
            unitIndex++;
        }

        return $"{value:0.#} {units[unitIndex]}";
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
