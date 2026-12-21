using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.Mvc;

namespace AzureStorageApi.Controllers;

[ApiController]
[Route("api/files")]
public class FilesController : ControllerBase
{
    private const string ContainerName = "files";
    private readonly BlobServiceClient _blobService;
    private readonly ILogger<FilesController> _logger;

    public FilesController(BlobServiceClient blobService, ILogger<FilesController> logger)
    {
        _blobService = blobService;
        _logger = logger;
    }

    private async Task<BlobContainerClient> GetContainerAsync()
    {
        var container = _blobService.GetBlobContainerClient(ContainerName);
        await container.CreateIfNotExistsAsync();
        return container;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("File is empty");

        var container = await GetContainerAsync();
        var blob = container.GetBlobClient(Path.GetFileName(file.FileName));

        await using var stream = file.OpenReadStream();
        await blob.UploadAsync(stream, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = file.ContentType }
        });

        _logger.LogInformation("Uploaded file {Name} ({Size} bytes)", blob.Name, file.Length);
        return Ok(new { fileName = blob.Name, size = file.Length });
    }

    [HttpGet]
    public async Task<IActionResult> GetFiles()
    {
        var container = await GetContainerAsync();
        var names = new List<string>();
        await foreach (BlobItem item in container.GetBlobsAsync())
        {
            names.Add(item.Name);
        }
        return Ok(names);
    }

    [HttpGet("download/{fileName}")]
    public async Task<IActionResult> Download(string fileName)
    {
        var container = await GetContainerAsync();
        var blob = container.GetBlobClient(fileName);

        if (!(await blob.ExistsAsync()).Value)
            return NotFound($"File '{fileName}' not found");

        var result = await blob.DownloadStreamingAsync();
        var contentType = result.Value.Details.ContentType ?? "application/octet-stream";
        return File(result.Value.Content, contentType, fileName);
    }

    [HttpDelete("{fileName}")]
    public async Task<IActionResult> Delete(string fileName)
    {
        var container = await GetContainerAsync();
        var deleted = await container.GetBlobClient(fileName).DeleteIfExistsAsync();

        _logger.LogInformation("Delete file {Name}: {Deleted}", fileName, deleted.Value);
        return deleted.Value ? NoContent() : NotFound();
    }
}