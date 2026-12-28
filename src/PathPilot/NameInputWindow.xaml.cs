using System.Windows;

namespace PathPilot;

public partial class NameInputWindow : Window
{
    public NameInputWindow(string title, string prompt, string initialValue)
    {
        InitializeComponent();
        Title = title;
        TitleText.Text = title;
        PromptText.Text = prompt;
        NameBox.Text = initialValue;
        NameBox.SelectAll();
        Loaded += (_, _) => NameBox.Focus();
    }

    public string Value => NameBox.Text.Trim();

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Value))
        {
            MessageBox.Show(this, "Введите имя элемента.", "PathPilot", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        DialogResult = true;
    }
}
