namespace FileBrowser.Models;

public record FileDescriptor(
    string Name,
    string RelativePath,
    bool IsDirectory,
    long SizeBytes,
    DateTime LastModifiedUtc
);

public record BrowseResult(
    string CurrentPath,
    string? ParentPath,
    IReadOnlyList<FileDescriptor> Folders,
    IReadOnlyList<FileDescriptor> Files
);