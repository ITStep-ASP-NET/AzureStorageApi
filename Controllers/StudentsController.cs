using Azure;
using Azure.Data.Tables;
using Microsoft.AspNetCore.Mvc;

namespace AzureStorageApi.Controllers;

public record StudentRequest(string Name, string Grade, string Group);
public record StudentResponse(string Id, string Group, string? Name, string? Grade);

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private const string TableName = "students";
    private readonly TableServiceClient _tableService;
    private readonly ILogger<StudentsController> _logger;

    public StudentsController(TableServiceClient tableService, ILogger<StudentsController> logger)
    {
        _tableService = tableService;
        _logger = logger;
    }

    private async Task<TableClient> GetTableAsync()
    {
        var table = _tableService.GetTableClient(TableName);
        await table.CreateIfNotExistsAsync();
        return table;
    }

    private static StudentResponse ToResponse(TableEntity e) =>
        new(e.RowKey, e.PartitionKey, e.GetString("Name"), e.GetString("Grade"));

    [HttpPost]
    public async Task<IActionResult> Add(StudentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Group))
            return BadRequest("Name and Group are required");

        var table = await GetTableAsync();
        var id = Guid.NewGuid().ToString();

        var entity = new TableEntity(request.Group, id)
        {
            { "Name", request.Name },
            { "Grade", request.Grade }
        };
        await table.AddEntityAsync(entity);

        _logger.LogInformation("Added student {Id} to group {Group}", id, request.Group);
        return Ok(new StudentResponse(id, request.Group, request.Name, request.Grade));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var table = await GetTableAsync();
        var students = new List<StudentResponse>();
        await foreach (var entity in table.QueryAsync<TableEntity>())
        {
            students.Add(ToResponse(entity));
        }
        return Ok(students);
    }

    [HttpGet("{group}/{id}")]
    public async Task<IActionResult> GetOne(string group, string id)
    {
        var table = await GetTableAsync();
        try
        {
            var response = await table.GetEntityAsync<TableEntity>(group, id);
            return Ok(ToResponse(response.Value));
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return NotFound();
        }
    }

    [HttpDelete("{group}/{id}")]
    public async Task<IActionResult> Delete(string group, string id)
    {
        var table = await GetTableAsync();
        await table.DeleteEntityAsync(group, id);
        _logger.LogInformation("Deleted student {Id} from group {Group}", id, group);
        return NoContent();
    }
}