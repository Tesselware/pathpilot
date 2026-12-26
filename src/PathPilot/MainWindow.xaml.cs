using System.Windows;
using System.Windows.Input;
using PathPilot.Core.Services;
using PathPilot.ViewModels;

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
            await viewModel.InitializeAsync();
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

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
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

    private void HelpButton_Click(object sender, RoutedEventArgs e)
    {
        var helpWindow = new HelpWindow
        {
            Owner = this
        };

        helpWindow.ShowDialog();
    }
}
