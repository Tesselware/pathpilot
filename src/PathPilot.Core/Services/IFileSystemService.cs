using PathPilot.Core.Models;

namespace PathPilot.Core.Services;

public interface IFileSystemService
{
    Task<IReadOnlyList<FileEntry>> ListDirectoryAsync(
        string path,
        CancellationToken cancellationToken = default);
}
