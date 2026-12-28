using System.Windows;
using System.Windows.Input;
using System.IO;
using System.Windows.Controls;
using PathPilot.Core.Services;
using PathPilot.ViewModels;
using PathPilot.Core.Models;

namespace PathPilot;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var viewModel = new MainViewModel(new FileSystemService());
        DataContext = viewModel;
        viewModel.ThemeChanged += ViewModel_ThemeChanged;

        var darkThemeArgument = Environment.GetCommandLineArgs()
            .Skip(1)
            .Any(argument => string.Equals(argument, "--dark", StringComparison.OrdinalIgnoreCase));

        if (darkThemeArgument || string.Equals(Environment.GetEnvironmentVariable("PATHPILOT_THEME"), "dark", StringComparison.OrdinalIgnoreCase))
        {
            viewModel.SetTheme(true);
        }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            if (viewModel.IsDarkThemeConfigured)
            {
                viewModel.SetTheme(true);
            }

            await viewModel.InitializeAsync();

            if (viewModel.IsFirstRun)
            {
                var welcomeWindow = new WelcomeWindow
                {
                    Owner = this
                };

                welcomeWindow.ShowDialog();
                viewModel.CompleteOnboarding();
            }
        }
    }

    private void ViewModel_ThemeChanged(object? sender, bool isDarkTheme)
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var themeDictionary = new ResourceDictionary
        {
            Source = new Uri(
                isDarkTheme ? "Themes/Dark.xaml" : "Themes/Light.xaml",
                UriKind.Relative)
        };

        if (dictionaries.Count > 0)
        {
            dictionaries[0] = themeDictionary;
        }
    }

    private async void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        var editingTextBox = Keyboard.FocusedElement is TextBox focusedTextBox && !focusedTextBox.IsReadOnly;
        if (editingTextBox &&
            Keyboard.Modifiers == ModifierKeys.Control &&
            e.Key is Key.C or Key.X or Key.V or Key.Z)
        {
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.L)
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.T)
        {
            viewModel.NewTabCommand.Execute(null);
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.W)
        {
            viewModel.CloseTabCommand.Execute(viewModel.ActiveTab);
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.Key == Key.Left)
        {
            viewModel.GoBackCommand.Execute(null);
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.Key == Key.Right)
        {
            viewModel.GoForwardCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.F5)
        {
            viewModel.RefreshCommand.Execute(null);
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.N)
        {
            await CreateFolderAsync(viewModel);
            e.Handled = true;
        }
        else if (e.Key == Key.F2)
        {
            await RenameAsync(viewModel);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete)
        {
            await DeleteAsync(viewModel);
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.Z)
        {
            viewModel.UndoCommand.Execute(null);
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C)
        {
            viewModel.CopySelection(cut: false);
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.X)
        {
            viewModel.CopySelection(cut: true);
            e.Handled = true;
        }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.V)
        {
            await PasteAsync(viewModel);
            e.Handled = true;
        }
    }

    private void FileList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && viewModel.SelectedEntry is not null)
        {
            viewModel.OpenEntryCommand.Execute(viewModel.SelectedEntry);
        }
    }

    private void FileList_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainViewModel viewModel && viewModel.SelectedEntry is not null)
        {
            viewModel.OpenEntryCommand.Execute(viewModel.SelectedEntry);
            e.Handled = true;
        }
    }

    private void FileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && FileList.SelectedItems is not null)
        {
            viewModel.SetSelection(FileList.SelectedItems.OfType<PathPilot.Core.Models.FileEntry>());
        }
    }

    private void HelpButton_Click(object sender, RoutedEventArgs e)
    {
        var helpWindow = new HelpWindow
        {
            Owner = this
        };

        helpWindow.ShowDialog();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            var settingsWindow = new SettingsWindow(viewModel)
            {
                Owner = this
            };

            settingsWindow.ShowDialog();
        }
    }

    private async void NewFolderButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await CreateFolderAsync(viewModel);
        }
    }

    private async void RenameButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await RenameAsync(viewModel);
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            await DeleteAsync(viewModel);
        }
    }

    private async Task CreateFolderAsync(MainViewModel viewModel)
    {
        var input = new NameInputWindow("Новая папка", "Введите имя новой папки", "Новая папка")
        {
            Owner = this
        };

        if (input.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var preview = viewModel.Operations.PreviewCreateFolder(viewModel.CurrentPath, input.Value);
            await ConfirmAndExecuteAsync(viewModel, preview);
        }
        catch (Exception exception) when (exception is IOException or ArgumentException)
        {
            ShowOperationError(exception);
        }
    }

    private async Task RenameAsync(MainViewModel viewModel)
    {
        if (viewModel.SelectedEntry is null)
        {
            MessageBox.Show(this, "Выберите файл или папку.", "PathPilot", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var input = new NameInputWindow("Переименовать", "Введите новое имя", viewModel.SelectedEntry.Name)
        {
            Owner = this
        };

        if (input.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var preview = viewModel.Operations.PreviewRename(viewModel.SelectedEntry.FullPath, input.Value);
            await ConfirmAndExecuteAsync(viewModel, preview);
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or FileNotFoundException)
        {
            ShowOperationError(exception);
        }
    }

    private async Task DeleteAsync(MainViewModel viewModel)
    {
        var paths = viewModel.GetSelectedPaths();
        if (paths.Count == 0)
        {
            MessageBox.Show(this, "Выберите файл или папку.", "PathPilot", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var preview = viewModel.Operations.PreviewDelete(paths);
            await ConfirmAndExecuteAsync(viewModel, preview);
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or FileNotFoundException)
        {
            ShowOperationError(exception);
        }
    }

    private async Task PasteAsync(MainViewModel viewModel)
    {
        try
        {
            var preview = viewModel.BuildPastePreview();
            if (preview is null)
            {
                MessageBox.Show(this, "Буфер PathPilot пуст.", "PathPilot", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            await ConfirmAndExecuteAsync(viewModel, preview);
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or FileNotFoundException)
        {
            ShowOperationError(exception);
        }
    }

    private async Task ConfirmAndExecuteAsync(MainViewModel viewModel, FileOperationPreview preview)
    {
        var confirmation = new OperationConfirmWindow(preview)
        {
            Owner = this
        };

        if (confirmation.ShowDialog() != true)
        {
            return;
        }

        try
        {
            await viewModel.ExecuteOperationAsync(preview);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            ShowOperationError(exception);
        }
    }

    private void ShowOperationError(Exception exception)
    {
        MessageBox.Show(this, exception.Message, "PathPilot · операция не выполнена", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
