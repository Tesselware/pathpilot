using System.Windows;
using System.Windows.Controls;
using PathPilot.Core.Models;

namespace PathPilot;

public partial class OperationConfirmWindow : Window
{
    public OperationConfirmWindow(FileOperationPreview preview)
    {
        InitializeComponent();
        Title = preview.Title;
        SummaryText.Text = preview.Summary;
        BackupNotice.Visibility = preview.CreatesBackup ? Visibility.Visible : Visibility.Collapsed;

        foreach (var source in preview.Sources)
        {
            SourcesList.Items.Add(new TextBlock
            {
                Text = source,
                TextWrapping = TextWrapping.Wrap,
                Foreground = (System.Windows.Media.Brush)FindResource("TextMutedBrush"),
                Margin = new Thickness(0, 0, 0, 6)
            });
        }

        if (preview.Destination is not null)
        {
            SourcesList.Items.Add(new TextBlock
            {
                Text = $"Назначение: {preview.Destination}",
                TextWrapping = TextWrapping.Wrap,
                Foreground = (System.Windows.Media.Brush)FindResource("AccentBrush"),
                Margin = new Thickness(0, 8, 0, 0)
            });
        }
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
