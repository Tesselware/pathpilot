using PathPilot.Core.Services;
using Xunit;

namespace PathPilot.Core.Tests;

public sealed class FileSystemServiceTests
{
    [Fact]
    public async Task ListDirectoryAsync_ReturnsFoldersBeforeFiles()
    {
        var root = CreateTemporaryDirectory();

        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Projects"));
            await File.WriteAllTextAsync(Path.Combine(root, "notes.txt"), "PathPilot");

            var service = new FileSystemService();
            var entries = await service.ListDirectoryAsync(root);

            Assert.Equal(2, entries.Count);
            Assert.Equal("Projects", entries[0].Name);
            Assert.True(entries[0].IsDirectory);
            Assert.Equal("notes.txt", entries[1].Name);
            Assert.False(entries[1].IsDirectory);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ListDirectoryAsync_ReportsMissingDirectory()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), $"pathpilot-missing-{Guid.NewGuid():N}");
        var service = new FileSystemService();

        await Assert.ThrowsAsync<DirectoryNotFoundException>(
            () => service.ListDirectoryAsync(missingPath));
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"pathpilot-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
