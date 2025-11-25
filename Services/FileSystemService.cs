using FileBrowser.Models;
using Microsoft.Extensions.Options;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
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

    public async Task SaveFileAsync(string? relativePath, IFormFile file)
    {
        var targetDir = ResolvePath(relativePath, expectDirectory: true);
        Directory.CreateDirectory(targetDir);
        var destination = Path.Combine(targetDir, Path.GetFileName(file.FileName));
        await using var stream = File.Create(destination);
        await file.CopyToAsync(stream);
    }
    public IReadOnlyList<FileDescriptor> Search(string query, string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Array.Empty<FileDescriptor>();
        }
        var target = ResolvePath(relativePath, expectDirectory: true);

        return Directory.EnumerateFileSystemEntries(target, "*", SearchOption.AllDirectories)
        .Where(path => Path.GetFileName(path).Contains(query, StringComparison.OrdinalIgnoreCase))
        .Select(ToDescriptor).OrderBy(item => item.RelativePath, StringComparer.OrdinalIgnoreCase).ToList();
    }
    public (string FullPath, string Name)? GetFile(string relativePath)
    {
        var target = ResolvePath(relativePath, expectDirectory: false);
        if (!File.Exists(target))
        {
            return null;
        }
        return (target, Path.GetFileName(target));
    }
    public FolderStats GetStats(string? relativePath)
    {
        var target = ResolvePath(relativePath, expectDirectory: true);
        int fileCount = 0, folderCount = 0;
        long totalBytes = 0;
        foreach (var dir in Directory.EnumerateDirectories(target, "*", SearchOption.AllDirectories))
        {
            folderCount++;
        }
        foreach (var file in Directory.EnumerateFiles(target, "*", SearchOption.AllDirectories))
        {
            fileCount++;
            totalBytes += new FileInfo(file).Length;
        }
        return new FolderStats(ToRelative(target), fileCount, folderCount, totalBytes);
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

        if (!combined.StartsWith(root, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Path traversal detected.");
        }
        if (expectDirectory && !Directory.Exists(combined))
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
