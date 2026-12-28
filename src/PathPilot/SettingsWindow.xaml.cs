using System.Windows;
using System.Windows.Controls;
using PathPilot.ViewModels;

namespace PathPilot;

public partial class SettingsWindow : Window
{
    private readonly MainViewModel _viewModel;

    public SettingsWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        ThemeCombo.SelectedIndex = viewModel.IsDarkThemeConfigured ? 1 : 0;
    }

    private void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        if (ThemeCombo.SelectedItem is ComboBoxItem item && item.Tag is string theme)
        {
            _viewModel.SetTheme(string.Equals(theme, "dark", StringComparison.OrdinalIgnoreCase));
        }

        DialogResult = true;
    }
}
