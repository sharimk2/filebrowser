using FileBrowser.Models;
using FileBrowser.Services;
using Microsoft.AspNetCore.Mvc;

namespace FileBrowser.Controllers;

[ApiController]
[Route("api/files")]
public class FileBrowserController : ControllerBase
{
    private readonly IFileSystemService _fs;

    public FileBrowserController(IFileSystemService fs)
    {
        _fs = fs;
    }

    [HttpGet]
    public ActionResult<BrowseResult> Browse([FromQuery] string? path = null)
    {
        try
        {
            return Ok(_fs.Browse(path));
        }
        catch (DirectoryNotFoundException)
        {
            return NotFound("Folder not found");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Path traversal"))
        {
            return BadRequest("Invalid path.");
        }
    }
    [HttpGet("search")]
    public ActionResult<IReadOnlyList<FileDescriptor>> Search(
        [FromQuery] string query,
        [FromQuery] string? path = null)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return BadRequest("Query is required");
        }

        return Ok(_fs.Search(query, path));
    }
    [HttpGet("stats")]
    public ActionResult<FolderStats> Stats([FromQuery] string? path = null)
    {
        try
        {
            var stats = _fs.GetStats(path);
            return Ok(stats);
        }
        catch (DirectoryNotFoundException)
        {
            return NotFound("Folder not found.");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Path traversal", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Invalid path.");
        }
    }
    [HttpGet("download")]
    public IActionResult Download([FromQuery] string path)
    {
        var file = _fs.GetFile(path);
        if (file is null) return NotFound();
        return PhysicalFile(file.Value.FullPath, "application/octet-stream", file.Value.Name);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> Upload([FromQuery] string? path, IFormFile file)
    {
        if (file is null || file.Length == 0) return BadRequest("File required.");
        await _fs.SaveFileAsync(path, file);
        return Created(string.Empty, null);
    }
}