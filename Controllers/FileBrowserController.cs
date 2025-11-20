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
        } catch (DirectoryNotFoundException)
        {
            return NotFound("Folder not found");
        } catch (InvalidOperationException ex) when (ex.Message.Contains("Path traversal")) {
            return BadRequest("Invalid path.");
        }
    }
}