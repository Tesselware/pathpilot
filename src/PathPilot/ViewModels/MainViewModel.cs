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
    private readonly FileOperationService _operationService;
    private readonly SettingsService _settingsService;
    private readonly AppSettings _settings;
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
    private string? _undoToken;
    private readonly List<string> _clipboardPaths = new();
    private bool _clipboardIsCut;

    public MainViewModel(
        IFileSystemService fileSystemService,
        FileOperationService? operationService = null,
        SettingsService? settingsService = null)
    {
        _fileSystemService = fileSystemService;
        _operationService = operationService ?? new FileOperationService();
        _settingsService = settingsService ?? new SettingsService();
        _settings = _settingsService.Load();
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
        UndoCommand = new AsyncRelayCommand(_ => UndoLastOperationAsync(), _ => CanUndo);

        Favorites = new ObservableCollection<SidebarLocation>(
            _settings.FavoritePaths
                .Where(Directory.Exists)
                .Select(path => new SidebarLocation(Path.GetFileName(path), path, "★", "Избранное")));
        RecentLocations = new ObservableCollection<SidebarLocation>(
            _settings.RecentPaths
                .Where(Directory.Exists)
                .Select(path => new SidebarLocation(Path.GetFileName(path), path, "◷", "Недавнее место")));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler<bool>? ThemeChanged;

    public ObservableCollection<TabState> Tabs { get; } = new();

    public ObservableCollection<FileEntry> VisibleEntries { get; } = new();

    public ObservableCollection<FileEntry> SelectedEntries { get; } = new();

    public ObservableCollection<SidebarLocation> Locations { get; }

    public ObservableCollection<WorkspaceChoice> Workspaces { get; }

    public ObservableCollection<SidebarLocation> Favorites { get; }

    public ObservableCollection<SidebarLocation> RecentLocations { get; }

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

    public AsyncRelayCommand UndoCommand { get; }

    public FileOperationService Operations => _operationService;

    public bool IsDarkThemeConfigured => string.Equals(_settings.Theme, "dark", StringComparison.OrdinalIgnoreCase);

    public bool CompactMode
    {
        get => _settings.CompactMode;
        set
        {
            if (_settings.CompactMode == value)
            {
                return;
            }

            _settings.CompactMode = value;
            OnPropertyChanged();
            SaveSettings();
        }
    }

    public bool ShowHiddenFiles
    {
        get => _settings.ShowHiddenFiles;
        set
        {
            if (_settings.ShowHiddenFiles == value)
            {
                return;
            }

            _settings.ShowHiddenFiles = value;
            OnPropertyChanged();
            SyncVisibleEntries();
            SaveSettings();
        }
    }

    public bool CanUndo => !string.IsNullOrWhiteSpace(_undoToken);

    public string CurrentProfileName => _settings.ActiveProfile;

    public bool IsFirstRun => !_settings.HasCompletedOnboarding;

    public void CompleteOnboarding()
    {
        _settings.HasCompletedOnboarding = true;
        SaveSettings();
        OnPropertyChanged(nameof(IsFirstRun));
    }

    public string SelectionSummary => SelectedEntries.Count switch
    {
        0 => "Ничего не выбрано",
        1 => "Выбран 1 элемент",
        _ => $"Выбрано элементов: {SelectedEntries.Count}"
    };

    public string ClipboardSummary => _clipboardPaths.Count == 0
        ? "Буфер пуст"
        : _clipboardIsCut ? $"Вырезано элементов: {_clipboardPaths.Count}" : $"Скопировано элементов: {_clipboardPaths.Count}";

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
            ? "Папка доступна для просмотра. Изменения требуют preview и подтверждения."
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
        var savedWorkspace = _settings.Workspaces.FirstOrDefault();
        var savedPaths = savedWorkspace?.Tabs
            .Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();

        if (savedPaths.Count == 0)
        {
            savedPaths.Add(_homePath);
        }

        foreach (var path in savedPaths)
        {
            Tabs.Add(new TabState(path));
        }

        var activeIndex = Math.Clamp(savedWorkspace?.ActiveTabIndex ?? 0, 0, Tabs.Count - 1);
        ActiveTab = Tabs[activeIndex];
    }

    private void CreateTab()
    {
        var tab = new TabState(_homePath);
        Tabs.Add(tab);
        ActiveTab = tab;
        _ = LoadTabAsync(tab);
        CloseTabCommand.RaiseCanExecuteChanged();
        SaveSettings();
    }

    private void SelectTab(TabState? tab)
    {
        if (tab is null || !Tabs.Contains(tab))
        {
            return;
        }

        ActiveTab = tab;
        SaveSettings();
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
        SaveSettings();
    }

    private async Task NavigateFromSidebarAsync(SidebarLocation? location)
    {
        if (location is not null && ActiveTab is not null)
        {
            RememberRecent(location.Path);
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
        RememberRecent(normalizedPath);
        tab.ErrorMessage = null;
        tab.NotifyHistoryChanged();
        SelectedEntry = null;
        SaveSettings();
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
            if ((!ShowHiddenFiles && entry.IsHidden) ||
                (query.Length > 0 && !entry.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)))
            {
                continue;
            }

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
        _settings.Theme = isDarkTheme ? "dark" : "light";
        SaveSettings();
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

    public IReadOnlyList<string> GetSelectedPaths()
    {
        return SelectedEntries.Count > 0
            ? SelectedEntries.Select(entry => entry.FullPath).ToArray()
            : SelectedEntry is null ? Array.Empty<string>() : [SelectedEntry.FullPath];
    }

    public void SetSelection(IEnumerable<FileEntry> entries)
    {
        SelectedEntries.Clear();
        foreach (var entry in entries.Distinct())
        {
            SelectedEntries.Add(entry);
        }

        SelectedEntry = SelectedEntries.FirstOrDefault();
        OnPropertyChanged(nameof(SelectionSummary));
    }

    public void CopySelection(bool cut)
    {
        var paths = GetSelectedPaths();
        _clipboardPaths.Clear();
        _clipboardPaths.AddRange(paths);
        _clipboardIsCut = cut;
        StatusText = cut ? "Элементы готовы к перемещению." : "Элементы скопированы в буфер PathPilot.";
        OnPropertyChanged(nameof(ClipboardSummary));
    }

    public FileOperationPreview? BuildPastePreview()
    {
        if (_clipboardPaths.Count == 0 || ActiveTab is null)
        {
            return null;
        }

        return _clipboardIsCut
            ? _operationService.PreviewMove(_clipboardPaths, ActiveTab.Path)
            : _operationService.PreviewCopy(_clipboardPaths, ActiveTab.Path);
    }

    public void ClearClipboard()
    {
        _clipboardPaths.Clear();
        _clipboardIsCut = false;
        OnPropertyChanged(nameof(ClipboardSummary));
    }

    public async Task<FileOperationResult> ExecuteOperationAsync(FileOperationPreview preview)
    {
        var result = await _operationService.ExecuteAsync(preview);
        _undoToken = result.UndoToken;
        StatusText = result.Message;
        OnPropertyChanged(nameof(CanUndo));
        UndoCommand.RaiseCanExecuteChanged();
        SaveSettings();

        if (preview.Kind == FileOperationKind.Move && _clipboardIsCut)
        {
            ClearClipboard();
        }

        if (ActiveTab is not null)
        {
            await LoadTabAsync(ActiveTab);
        }

        return result;
    }

    public async Task UndoLastOperationAsync()
    {
        if (string.IsNullOrWhiteSpace(_undoToken))
        {
            return;
        }

        var token = _undoToken;
        _undoToken = null;
        await _operationService.UndoAsync(token);
        StatusText = "Последняя операция отменена.";
        OnPropertyChanged(nameof(CanUndo));
        UndoCommand.RaiseCanExecuteChanged();

        if (ActiveTab is not null)
        {
            await LoadTabAsync(ActiveTab);
        }
    }

    public void RememberRecent(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        _settings.RecentPaths.RemoveAll(item => string.Equals(item, path, StringComparison.OrdinalIgnoreCase));
        _settings.RecentPaths.Insert(0, path);
        if (_settings.RecentPaths.Count > 12)
        {
            _settings.RecentPaths.RemoveRange(12, _settings.RecentPaths.Count - 12);
        }

        RecentLocations.Clear();
        foreach (var recentPath in _settings.RecentPaths.Where(Directory.Exists))
        {
            RecentLocations.Add(new SidebarLocation(Path.GetFileName(recentPath), recentPath, "◷", "Недавнее место"));
        }

        SaveSettings();
    }

    public void ToggleFavorite(string path)
    {
        if (_settings.FavoritePaths.Any(item => string.Equals(item, path, StringComparison.OrdinalIgnoreCase)))
        {
            _settings.FavoritePaths.RemoveAll(item => string.Equals(item, path, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            _settings.FavoritePaths.Insert(0, path);
        }

        Favorites.Clear();
        foreach (var favoritePath in _settings.FavoritePaths.Where(Directory.Exists))
        {
            Favorites.Add(new SidebarLocation(Path.GetFileName(favoritePath), favoritePath, "★", "Избранное"));
        }

        SaveSettings();
    }

    private void SaveSettings()
    {
        try
        {
            var workspace = _settings.Workspaces.FirstOrDefault() ?? new WorkspaceSettings();
            if (!_settings.Workspaces.Contains(workspace))
            {
                _settings.Workspaces.Add(workspace);
            }

            workspace.Tabs = Tabs.Select(tab => tab.Path).ToList();
            workspace.ActiveTabIndex = Math.Max(0, ActiveTab is null ? 0 : Tabs.IndexOf(ActiveTab));
            _settingsService.Save(_settings);
        }
        catch (IOException)
        {
            StatusText = "Настройки не удалось сохранить.";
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
