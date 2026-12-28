using System.Collections.Concurrent;
using PathPilot.Core.Models;

namespace PathPilot.Core.Services;

public sealed class FileOperationService : IFileOperationService
{
    private readonly string _backupRoot;
    private readonly ConcurrentDictionary<string, UndoAction> _undoActions = new();

    public FileOperationService(string? appDataRoot = null)
    {
        var root = appDataRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware",
            "PathPilot");

        _backupRoot = Path.Combine(root, "Backups");
    }

    public FileOperationPreview PreviewCreateFolder(string parentPath, string name)
    {
        EnsureDirectory(parentPath);
        ValidateName(name);
        var destination = Path.Combine(parentPath, name);

        if (File.Exists(destination) || Directory.Exists(destination))
        {
            throw new IOException("Элемент с таким именем уже существует.");
        }

        return new FileOperationPreview(
            FileOperationKind.CreateFolder,
            "Создать папку",
            $"Будет создана папка «{name}».",
            Array.Empty<string>(),
            destination,
            IsDestructive: false,
            CreatesBackup: false,
            ProposedName: name);
    }

    public FileOperationPreview PreviewRename(string path, string newName)
    {
        EnsureExisting(path);
        ValidateName(newName);
        var destination = Path.Combine(Path.GetDirectoryName(path)!, newName);

        if (File.Exists(destination) || Directory.Exists(destination))
        {
            throw new IOException("Элемент с таким именем уже существует.");
        }

        return new FileOperationPreview(
            FileOperationKind.Rename,
            "Переименовать",
            $"«{Path.GetFileName(path)}» будет переименован в «{newName}».",
            [path],
            destination,
            IsDestructive: false,
            CreatesBackup: false,
            ProposedName: newName);
    }

    public FileOperationPreview PreviewCopy(IReadOnlyList<string> sources, string destination)
    {
        ValidateSourcesAndDestination(sources, destination);
        return new FileOperationPreview(
            FileOperationKind.Copy,
            "Копировать",
            $"Будет скопировано элементов: {sources.Count}.",
            sources,
            destination,
            IsDestructive: false,
            CreatesBackup: false);
    }

    public FileOperationPreview PreviewMove(IReadOnlyList<string> sources, string destination)
    {
        ValidateSourcesAndDestination(sources, destination);
        return new FileOperationPreview(
            FileOperationKind.Move,
            "Переместить",
            $"Будет перемещено элементов: {sources.Count}.",
            sources,
            destination,
            IsDestructive: false,
            CreatesBackup: false);
    }

    public FileOperationPreview PreviewDelete(IReadOnlyList<string> sources)
    {
        if (sources.Count == 0)
        {
            throw new ArgumentException("Не выбраны элементы для удаления.", nameof(sources));
        }

        foreach (var source in sources)
        {
            EnsureExisting(source);
        }

        return new FileOperationPreview(
            FileOperationKind.Delete,
            "Удалить элементы",
            $"Будет создана резервная копия и удалено элементов: {sources.Count}.",
            sources,
            null,
            IsDestructive: true,
            CreatesBackup: true);
    }

    public Task<FileOperationResult> ExecuteAsync(
        FileOperationPreview preview,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ExecuteCore(preview, cancellationToken), cancellationToken);
    }

    public Task UndoAsync(string undoToken, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => UndoCore(undoToken, cancellationToken), cancellationToken);
    }

    private FileOperationResult ExecuteCore(FileOperationPreview preview, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return preview.Kind switch
        {
            FileOperationKind.CreateFolder => ExecuteCreateFolder(preview),
            FileOperationKind.Rename => ExecuteRename(preview),
            FileOperationKind.Copy => ExecuteCopy(preview, cancellationToken),
            FileOperationKind.Move => ExecuteMove(preview),
            FileOperationKind.Delete => ExecuteDelete(preview, cancellationToken),
            _ => throw new NotSupportedException($"Unsupported operation {preview.Kind}")
        };
    }

    private FileOperationResult ExecuteCreateFolder(FileOperationPreview preview)
    {
        Directory.CreateDirectory(preview.Destination!);
        var token = RegisterUndo(new UndoAction(FileOperationKind.CreateFolder, [preview.Destination!], null, null));
        return new FileOperationResult(preview.Kind, "Папка создана.", token, null, [preview.Destination!]);
    }

    private FileOperationResult ExecuteRename(FileOperationPreview preview)
    {
        var source = preview.Sources[0];
        MovePath(source, preview.Destination!);
        var token = RegisterUndo(new UndoAction(FileOperationKind.Rename, [preview.Destination!], source, null));
        return new FileOperationResult(preview.Kind, "Элемент переименован.", token, null, [preview.Destination!]);
    }

    private FileOperationResult ExecuteCopy(FileOperationPreview preview, CancellationToken cancellationToken)
    {
        var affected = new List<string>();
        foreach (var source in preview.Sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var destination = Path.Combine(preview.Destination!, Path.GetFileName(source));
            CopyPath(source, destination);
            affected.Add(destination);
        }

        var token = RegisterUndo(new UndoAction(FileOperationKind.Copy, affected, null, null));
        return new FileOperationResult(preview.Kind, "Элементы скопированы.", token, null, affected);
    }

    private FileOperationResult ExecuteMove(FileOperationPreview preview)
    {
        var affected = new List<string>();
        var originalSources = new List<string>();
        foreach (var source in preview.Sources)
        {
            var destination = Path.Combine(preview.Destination!, Path.GetFileName(source));
            MovePath(source, destination);
            affected.Add(destination);
            originalSources.Add(source);
        }

        var token = RegisterUndo(new UndoAction(FileOperationKind.Move, affected, null, originalSources));
        return new FileOperationResult(preview.Kind, "Элементы перемещены.", token, null, affected);
    }

    private FileOperationResult ExecuteDelete(FileOperationPreview preview, CancellationToken cancellationToken)
    {
        var backupPath = Path.Combine(_backupRoot, DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));
        Directory.CreateDirectory(backupPath);
        var backupEntries = new List<BackupEntry>();

        try
        {
            foreach (var source in preview.Sources)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var backup = Path.Combine(backupPath, Path.GetFileName(source));
                CopyPath(source, backup);
                backupEntries.Add(new BackupEntry(source, backup));
            }

            foreach (var source in preview.Sources)
            {
                DeletePath(source);
            }
        }
        catch
        {
            if (Directory.Exists(backupPath))
            {
                Directory.Delete(backupPath, recursive: true);
            }

            throw;
        }

        var token = RegisterUndo(new UndoAction(FileOperationKind.Delete, [], null, null, backupEntries));
        return new FileOperationResult(preview.Kind, "Элементы удалены. Резервная копия сохранена для undo.", token, backupPath, preview.Sources);
    }

    private void UndoCore(string undoToken, CancellationToken cancellationToken)
    {
        if (!_undoActions.TryRemove(undoToken, out var action))
        {
            throw new InvalidOperationException("Операция undo больше недоступна.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        switch (action.Kind)
        {
            case FileOperationKind.CreateFolder:
                DeletePath(action.Paths[0]);
                break;
            case FileOperationKind.Rename:
                MovePath(action.Paths[0], action.ReversePath!);
                break;
            case FileOperationKind.Copy:
                foreach (var path in action.Paths)
                {
                    DeletePath(path);
                }

                break;
            case FileOperationKind.Move:
                for (var index = 0; index < action.Paths.Count; index++)
                {
                    MovePath(action.Paths[index], action.OriginalSources![index]);
                }

                break;
            case FileOperationKind.Delete:
                foreach (var backup in action.Backups!)
                {
                    CopyPath(backup.BackupPath, backup.OriginalPath);
                }

                break;
        }
    }

    private string RegisterUndo(UndoAction action)
    {
        var token = Guid.NewGuid().ToString("N");
        _undoActions[token] = action;
        return token;
    }

    private static void ValidateSourcesAndDestination(IReadOnlyList<string> sources, string destination)
    {
        if (sources.Count == 0)
        {
            throw new ArgumentException("Не выбраны элементы.", nameof(sources));
        }

        EnsureDirectory(destination);
        foreach (var source in sources)
        {
            EnsureExisting(source);
            if (string.Equals(Path.GetFullPath(source), Path.GetFullPath(destination), StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("Источник и назначение должны отличаться.");
            }
        }
    }

    private static void EnsureExisting(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            throw new FileNotFoundException("Элемент не найден.", path);
        }
    }

    private static void EnsureDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException($"Папка не найдена: {path}");
        }
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException("Недопустимое имя элемента.", nameof(name));
        }
    }

    private static void MovePath(string source, string destination)
    {
        if (Directory.Exists(source))
        {
            Directory.Move(source, destination);
        }
        else
        {
            File.Move(source, destination);
        }
    }

    private static void CopyPath(string source, string destination)
    {
        if (Directory.Exists(source))
        {
            Directory.CreateDirectory(destination);
            foreach (var directory in Directory.EnumerateDirectories(source))
            {
                CopyPath(directory, Path.Combine(destination, Path.GetFileName(directory)));
            }

            foreach (var file in Directory.EnumerateFiles(source))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: false);
            }
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(source, destination, overwrite: false);
        }
    }

    private static void DeletePath(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
        else if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private sealed record UndoAction(
        FileOperationKind Kind,
        IReadOnlyList<string> Paths,
        string? ReversePath,
        IReadOnlyList<string>? OriginalSources,
        IReadOnlyList<BackupEntry>? Backups = null);

    private sealed record BackupEntry(string OriginalPath, string BackupPath);
}
