namespace PathPilot.Core.Models;

public sealed record FileEntry(
    string Name,
    string FullPath,
    bool IsDirectory,
    long? Size,
    DateTime? LastWriteTimeUtc,
    bool IsHidden,
    string Extension)
{
    public string Kind => IsDirectory ? "Folder" : "File";
}
