using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using PathPilot.Core.Models;

namespace PathPilot.ViewModels;

public sealed class TabState : INotifyPropertyChanged
{
    private string _path;
    private bool _isActive;
    private bool _isLoading;
    private string? _errorMessage;

    public TabState(string path)
    {
        _path = path;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<FileEntry> Entries { get; } = new();

    public Stack<string> BackStack { get; } = new();

    public Stack<string> ForwardStack { get; } = new();

    public string Path
    {
        get => _path;
        private set
        {
            if (_path == value)
            {
                return;
            }

            _path = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Title));
        }
    }

    public string Title
    {
        get
        {
            var trimmed = System.IO.Path.TrimEndingDirectorySeparator(Path);
            var name = System.IO.Path.GetFileName(trimmed);
            return string.IsNullOrWhiteSpace(name) ? Path : name;
        }
    }

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value)
            {
                return;
            }

            _isActive = value;
            OnPropertyChanged();
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading == value)
            {
                return;
            }

            _isLoading = value;
            OnPropertyChanged();
        }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set
        {
            if (_errorMessage == value)
            {
                return;
            }

            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    public bool CanGoBack => BackStack.Count > 0;

    public bool CanGoForward => ForwardStack.Count > 0;

    public void SetPath(string path)
    {
        Path = path;
    }

    public void NotifyHistoryChanged()
    {
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(CanGoForward));
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
