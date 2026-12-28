namespace PathPilot.Core.Models;

public enum FileOperationKind
{
    CreateFolder,
    Rename,
    Copy,
    Move,
    Delete,
    Restore
}

public sealed record FileOperationPreview(
    FileOperationKind Kind,
    string Title,
    string Summary,
    IReadOnlyList<string> Sources,
    string? Destination,
    bool IsDestructive,
    bool CreatesBackup,
    string? ProposedName = null);

public sealed record FileOperationResult(
    FileOperationKind Kind,
    string Message,
    string? UndoToken,
    string? BackupPath,
    IReadOnlyList<string> AffectedPaths);
