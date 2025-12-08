using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;

namespace EnterpriseRAG.Infrastructure.Services;

/// <summary>
/// Mock implementation of IEmailService for development and testing.
/// Logs email details instead of actually sending.
/// </summary>
public class MockEmailService : IEmailService
{
    private readonly ILogger<MockEmailService> _logger;
    private readonly Random _random = new();

    public MockEmailService(ILogger<MockEmailService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<EmailResult> SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        // Simulate network delay (100-500ms)
        var delay = _random.Next(100, 501);
        await Task.Delay(delay, cancellationToken);

        // Generate fake message ID
        var messageId = $"mock-{Guid.NewGuid():N}";

        _logger.LogInformation(
            "[MOCK EMAIL] Sent email to {To} with subject '{Subject}'. MessageId: {MessageId}, Delay: {Delay}ms",
            to,
            subject,
            messageId,
            delay);

        _logger.LogDebug(
            "[MOCK EMAIL] Body content ({BodyLength} chars): {BodyPreview}...",
            body.Length,
            body.Length > 100 ? body[..100] : body);

        return new EmailResult(
            Success: true,
            MessageId: messageId,
            Error: null);
    }
}
