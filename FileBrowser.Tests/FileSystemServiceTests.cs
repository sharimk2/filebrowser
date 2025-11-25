using System;
using System.IO;
using System.Linq;
using FileBrowser.Models;
using FileBrowser.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace FileBrowser.Tests;

public class FileSystemServiceTests
{
    [Fact]
    public void GetStats_ReturnsCountsAndSizes_ForRoot()
    {
        var (service, root) = CreateService();
        var docsDir = Directory.CreateDirectory(Path.Combine(root, "docs"));
        var imagesDir = Directory.CreateDirectory(Path.Combine(root, "images"));
        var rootFile = Path.Combine(root, "readme.txt");
        var nestedFile = Path.Combine(docsDir.FullName, "guide.md");
        var imageFile = Path.Combine(imagesDir.FullName, "photo.jpg");

        File.WriteAllText(rootFile, "hello world");
        File.WriteAllText(nestedFile, "## heading");
        File.WriteAllBytes(imageFile, new byte[] { 0x01, 0x02, 0x03 });

        try
        {
            var stats = service.GetStats(null);
            var expectedBytes = new FileInfo(rootFile).Length
                                + new FileInfo(nestedFile).Length
                                + new FileInfo(imageFile).Length;

            Assert.Equal("/", stats.CurrentPath);
            Assert.Equal(3, stats.FileCount);
            Assert.Equal(2, stats.FolderCount);
            Assert.Equal(expectedBytes, stats.TotalBytes);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Browse_ReturnsOrderedFoldersAndFiles()
    {
        var (service, root) = CreateService();
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Zulu"));
            Directory.CreateDirectory(Path.Combine(root, "alpha"));
            File.WriteAllText(Path.Combine(root, "notes.txt"), "one");
            File.WriteAllText(Path.Combine(root, "beta.txt"), "two");

            var result = service.Browse(null);

            Assert.Equal(new[] { "/alpha", "/Zulu" }, result.Folders.Select(f => f.RelativePath));
            Assert.Equal(new[] { "/beta.txt", "/notes.txt" }, result.Files.Select(f => f.RelativePath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Search_FindsMatchesInSubdirectories()
    {
        var (service, root) = CreateService();
        try
        {
            var reports = Directory.CreateDirectory(Path.Combine(root, "reports"));
            File.WriteAllText(Path.Combine(root, "todo.txt"), "later");
            File.WriteAllText(Path.Combine(reports.FullName, "report-2024.txt"), "summary");
            File.WriteAllText(Path.Combine(reports.FullName, "notes.md"), "misc");

            var matches = service.Search("report", null);

            Assert.Equal(2, matches.Count);
            Assert.Contains(matches, descriptor => descriptor.RelativePath == "/reports");
            Assert.Contains(matches, descriptor => descriptor.RelativePath == "/reports/report-2024.txt");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GetFile_ReturnsNull_WhenMissing()
    {
        var (service, root) = CreateService();
        try
        {
            var file = service.GetFile("missing.txt");
            Assert.Null(file);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static (FileSystemService Service, string Root) CreateService()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var service = new FileSystemService(Options.Create(new FileBrowserOptions { RootPath = root }));
        return (service, root);
    }
}
