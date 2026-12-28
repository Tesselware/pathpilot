using PathPilot.Core.Models;
using PathPilot.Core.Services;
using Xunit;

namespace PathPilot.Core.Tests;

public sealed class FileOperationServiceTests
{
    [Fact]
    public async Task CreateFolder_ExecuteAndUndo_RestoresOriginalState()
    {
        var root = CreateTemporaryDirectory();
        var backupRoot = Path.Combine(root, "appdata");

        try
        {
            var service = new FileOperationService(backupRoot);
            var preview = service.PreviewCreateFolder(root, "New folder");

            var result = await service.ExecuteAsync(preview);

            Assert.True(Directory.Exists(Path.Combine(root, "New folder")));
            Assert.NotNull(result.UndoToken);

            await service.UndoAsync(result.UndoToken!);

            Assert.False(Directory.Exists(Path.Combine(root, "New folder")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Delete_UsesBackup_AndUndoRestoresFile()
    {
        var root = CreateTemporaryDirectory();
        var backupRoot = Path.Combine(root, "appdata");
        var file = Path.Combine(root, "notes.txt");

        try
        {
            await File.WriteAllTextAsync(file, "PathPilot fixture");
            var service = new FileOperationService(backupRoot);
            var preview = service.PreviewDelete([file]);

            var result = await service.ExecuteAsync(preview);

            Assert.False(File.Exists(file));
            Assert.True(Directory.Exists(result.BackupPath));

            await service.UndoAsync(result.UndoToken!);

            Assert.Equal("PathPilot fixture", await File.ReadAllTextAsync(file));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task CopyAndMove_KeepUndoableHistory()
    {
        var root = CreateTemporaryDirectory();
        var source = Path.Combine(root, "source.txt");
        var destination = Path.Combine(root, "destination");

        try
        {
            await File.WriteAllTextAsync(source, "copy fixture");
            Directory.CreateDirectory(destination);
            var service = new FileOperationService(Path.Combine(root, "appdata"));

            var copy = await service.ExecuteAsync(service.PreviewCopy([source], destination));
            var copied = Path.Combine(destination, "source.txt");
            Assert.True(File.Exists(copied));
            await service.UndoAsync(copy.UndoToken!);
            Assert.False(File.Exists(copied));

            var move = await service.ExecuteAsync(service.PreviewMove([source], destination));
            Assert.False(File.Exists(source));
            Assert.True(File.Exists(copied));
            await service.UndoAsync(move.UndoToken!);
            Assert.True(File.Exists(source));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SettingsService_RoundTripsProfilesAndRecentPaths()
    {
        var root = CreateTemporaryDirectory();

        try
        {
            var service = new SettingsService(root);
            var settings = new AppSettings
            {
                ActiveProfile = "Рабочий",
                Theme = "dark",
                CompactMode = true,
                RecentPaths = ["C:\\Projects"],
                FavoritePaths = ["C:\\Projects\\PathPilot"]
            };

            service.Save(settings);
            var restored = service.Load();

            Assert.Equal("Рабочий", restored.ActiveProfile);
            Assert.Equal("dark", restored.Theme);
            Assert.True(restored.CompactMode);
            Assert.Equal("C:\\Projects", Assert.Single(restored.RecentPaths));
            Assert.Equal("C:\\Projects\\PathPilot", Assert.Single(restored.FavoritePaths));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pathpilot-ops-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
