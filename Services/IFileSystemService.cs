using FileBrowser.Models;

namespace FileBrowser.Services;

public interface IFileSystemService
{
    BrowseResult Browse(string? relativePath);
}