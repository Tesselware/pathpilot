using PathPilot.Core.Models;

namespace PathPilot.Core.Services;

public sealed class FileSystemService : IFileSystemService
{
    public Task<IReadOnlyList<FileEntry>> ListDirectoryAsync(
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return Task.Run(
            () => EnumerateDirectory(path, cancellationToken),
            cancellationToken);
    }

    private static IReadOnlyList<FileEntry> EnumerateDirectory(
        string path,
        CancellationToken cancellationToken)
    {
        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException($"Directory not found: {path}");
        }

        var entries = new List<FileEntry>();
        var enumerationOptions = new EnumerationOptions
        {
            IgnoreInaccessible = false,
            RecurseSubdirectories = false,
            ReturnSpecialDirectories = false,
            AttributesToSkip = 0
        };

        foreach (var entryPath in Directory.EnumerateFileSystemEntries(path, "*", enumerationOptions))
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var attributes = File.GetAttributes(entryPath);
                var isDirectory = attributes.HasFlag(FileAttributes.Directory);
                var name = Path.GetFileName(entryPath);
                var lastWriteTimeUtc = File.GetLastWriteTimeUtc(entryPath);
                long? size = null;

                if (!isDirectory)
                {
                    size = new FileInfo(entryPath).Length;
                }

                entries.Add(
                    new FileEntry(
                        name,
                        entryPath,
                        isDirectory,
                        size,
                        lastWriteTimeUtc,
                        attributes.HasFlag(FileAttributes.Hidden),
                        isDirectory ? string.Empty : Path.GetExtension(entryPath)));
            }
            catch (IOException)
            {
                // One transient item should not hide the rest of the folder.
            }
            catch (UnauthorizedAccessException)
            {
                // The row is omitted when metadata cannot be read safely.
            }
        }

        return entries
            .OrderByDescending(entry => entry.IsDirectory)
            .ThenBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();
    }
}
