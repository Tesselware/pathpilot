using PathPilot.Core.Models;

namespace PathPilot.Core.Services;

public interface IFileOperationService
{
    FileOperationPreview PreviewCreateFolder(string parentPath, string name);

    FileOperationPreview PreviewRename(string path, string newName);

    FileOperationPreview PreviewCopy(IReadOnlyList<string> sources, string destination);

    FileOperationPreview PreviewMove(IReadOnlyList<string> sources, string destination);

    FileOperationPreview PreviewDelete(IReadOnlyList<string> sources);

    Task<FileOperationResult> ExecuteAsync(
        FileOperationPreview preview,
        CancellationToken cancellationToken = default);

    Task UndoAsync(string undoToken, CancellationToken cancellationToken = default);
}
