using Azure.Storage.Queues;
using Microsoft.AspNetCore.Mvc;

namespace AzureStorageApi.Controllers;

public record QueueMessageRequest(string Text);

[ApiController]
[Route("api/queue")]
public class QueueController : ControllerBase
{
    private const string QueueName = "student-queue";
    private readonly QueueServiceClient _queueService;
    private readonly ILogger<QueueController> _logger;

    public QueueController(QueueServiceClient queueService, ILogger<QueueController> logger)
    {
        _queueService = queueService;
        _logger = logger;
    }

    private async Task<QueueClient> GetQueueAsync()
    {
        var queue = _queueService.GetQueueClient(QueueName);
        await queue.CreateIfNotExistsAsync();
        return queue;
    }

    [HttpPost("send")]
    public async Task<IActionResult> Send(QueueMessageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text))
            return BadRequest("Text is required");

        var queue = await GetQueueAsync();
        await queue.SendMessageAsync(request.Text);

        _logger.LogInformation("Message sent to queue: {Text}", request.Text);
        return Ok(new { sent = request.Text });
    }

    [HttpGet("peek")]
    public async Task<IActionResult> Peek()
    {
        var queue = await GetQueueAsync();
        var response = await queue.PeekMessagesAsync(maxMessages: 10);
        var texts = response.Value.Select(m => m.MessageText).ToList();
        return Ok(texts);
    }

    [HttpGet("receive")]
    public async Task<IActionResult> Receive()
    {
        var queue = await GetQueueAsync();
        var response = await queue.ReceiveMessageAsync();
        var message = response.Value;

        if (message == null)
            return NotFound("Queue is empty");

        await queue.DeleteMessageAsync(message.MessageId, message.PopReceipt);

        _logger.LogInformation("Message received and deleted: {Id}", message.MessageId);
        return Ok(new { id = message.MessageId, text = message.MessageText });
    }
}