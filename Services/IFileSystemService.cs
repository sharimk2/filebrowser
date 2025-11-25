using FileBrowser.Models;

namespace FileBrowser.Services;

public interface IFileSystemService
{
    BrowseResult Browse(string? relativePath);
    IReadOnlyList<FileDescriptor> Search(string query, string? relativePath);
    FolderStats GetStats(string? relativePath);
    (string FullPath, string Name)? GetFile(string relativePath);
    Task SaveFileAsync(string? relativePath, IFormFile file);
}