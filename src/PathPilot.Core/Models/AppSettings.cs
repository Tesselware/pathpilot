namespace PathPilot.Core.Models;

public sealed class AppSettings
{
    public bool HasCompletedOnboarding { get; set; }

    public string ActiveProfile { get; set; } = "Основной профиль";

    public string Theme { get; set; } = "light";

    public bool CompactMode { get; set; }

    public bool ShowHiddenFiles { get; set; } = true;

    public List<string> RecentPaths { get; set; } = new();

    public List<string> FavoritePaths { get; set; } = new();

    public List<WorkspaceSettings> Workspaces { get; set; } =
    [
        new WorkspaceSettings
        {
            Name = "Рабочее пространство",
            Tabs = new()
        }
    ];
}

public sealed class WorkspaceSettings
{
    public string Name { get; set; } = "Рабочее пространство";

    public List<string> Tabs { get; set; } = new();

    public int ActiveTabIndex { get; set; }
}
