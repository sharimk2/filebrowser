using FileBrowser.Models;
using Microsoft.Extensions.Options;
using System;
using System.IO;
using System.Linq;
namespace FileBrowser.Services;

public class FileSystemService : IFileSystemService
{
    private readonly string root;

    public FileSystemService(IOptions<FileBrowserOptions> options)
    {
        var configured = options.Value.RootPath;
        root = string.IsNullOrWhiteSpace(configured) ? Path.GetFullPath(".") : Path.GetFullPath(configured);
        Directory.CreateDirectory(root);
    }

    public BrowseResult Browse(string? relativePath)
    {
        var target = ResolvePath(relativePath, expectDirectory: true);

        var folders = Directory.GetDirectories(target)
            .Select(ToDescriptor)
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var files = Directory.GetFiles(target)
            .Select(ToDescriptor)
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var relative = ToRelative(target);
        var parent = relative == "/" ? null : ToRelative(Path.GetDirectoryName(target)!);

        return new BrowseResult(relative, parent, folders, files);

    }
    private FileDescriptor ToDescriptor(string fullPath)
    {
        var info = new FileInfo(fullPath);
        var isDir = info.Attributes.HasFlag(FileAttributes.Directory);
        var size = isDir ? 0 : info.Length;
        var relative = ToRelative(fullPath);

        return new FileDescriptor(
            Name: info.Name,
            RelativePath: relative,
            IsDirectory: isDir,
            SizeBytes: size,
            LastModifiedUtc: info.LastWriteTimeUtc
        );
    }
    private string ResolvePath(string? relativePath, bool expectDirectory)
    {
        var trimmed = string.IsNullOrWhiteSpace(relativePath) ? string.Empty : relativePath.TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        var combined = Path.GetFullPath(Path.Combine(root, trimmed));

        if(!combined.StartsWith(root, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Path traversal detected.");
        }
        if(expectDirectory && !Directory.Exists(combined))
        {
            throw new DirectoryNotFoundException();
        }
        return combined;
    }
    private string ToRelative(string fullPath)
    {
        var suffix = fullPath[root.Length..].TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return suffix.Length == 0 ? "/" : '/' + suffix.Replace(Path.DirectorySeparatorChar, '/');
    }
}
