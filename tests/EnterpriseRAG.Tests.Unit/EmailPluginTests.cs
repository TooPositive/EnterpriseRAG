using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace EnterpriseRAG.Tests.Unit;

public class EmailPluginTests
{
    private readonly Mock<IEmailService> _emailServiceMock;
    private readonly Mock<ILogger<EmailPlugin>> _loggerMock;
    private readonly EmailPlugin _plugin;

    public EmailPluginTests()
    {
        _emailServiceMock = new Mock<IEmailService>();
        _loggerMock = new Mock<ILogger<EmailPlugin>>();

        _plugin = new EmailPlugin(
            _emailServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task SendEmailAsync_WithEmptyTo_ReturnsError()
    {
        // Arrange
        var to = "";
        var subject = "Test Subject";
        var body = "Test Body";

        // Act
        var result = await _plugin.SendEmailAsync(to, subject, body);

        // Assert
        Assert.Contains("Recipient email address is required", result);
    }

    [Fact]
    public async Task SendEmailAsync_WithEmptySubject_ReturnsError()
    {
        // Arrange
        var to = "test@example.com";
        var subject = "";
        var body = "Test Body";

        // Act
        var result = await _plugin.SendEmailAsync(to, subject, body);

        // Assert
        Assert.Contains("Email subject is required", result);
    }

    [Fact]
    public async Task SendEmailAsync_WithEmptyBody_ReturnsError()
    {
        // Arrange
        var to = "test@example.com";
        var subject = "Test Subject";
        var body = "";

        // Act
        var result = await _plugin.SendEmailAsync(to, subject, body);

        // Assert
        Assert.Contains("Email body is required", result);
    }

    [Fact]
    public async Task SendEmailAsync_WithValidInput_CallsEmailService()
    {
        // Arrange
        var to = "recipient@example.com";
        var subject = "Test Subject";
        var body = "Test Body Content";

        _emailServiceMock
            .Setup(e => e.SendAsync(to, subject, body, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmailResult(true, "msg-12345", null));

        // Act
        await _plugin.SendEmailAsync(to, subject, body);

        // Assert
        _emailServiceMock.Verify(
            e => e.SendAsync(to, subject, body, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SendEmailAsync_OnSuccess_ReturnsSuccessMessage()
    {
        // Arrange
        var to = "recipient@example.com";
        var subject = "Test Subject";
        var body = "Test Body Content";
        var messageId = "msg-12345";

        _emailServiceMock
            .Setup(e => e.SendAsync(to, subject, body, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmailResult(true, messageId, null));

        // Act
        var result = await _plugin.SendEmailAsync(to, subject, body);

        // Assert
        Assert.Contains("Email sent successfully", result);
        Assert.Contains(to, result);
        Assert.Contains(messageId, result);
    }

    [Fact]
    public async Task SendEmailAsync_OnFailure_ReturnsErrorMessage()
    {
        // Arrange
        var to = "recipient@example.com";
        var subject = "Test Subject";
        var body = "Test Body Content";
        var errorMessage = "SMTP server unavailable";

        _emailServiceMock
            .Setup(e => e.SendAsync(to, subject, body, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmailResult(false, "", errorMessage));

        // Act
        var result = await _plugin.SendEmailAsync(to, subject, body);

        // Assert
        Assert.Contains("Failed to send email", result);
        Assert.Contains(errorMessage, result);
    }

    [Fact]
    public async Task SendEmailAsync_OnException_ReturnsErrorMessage()
    {
        // Arrange
        var to = "recipient@example.com";
        var subject = "Test Subject";
        var body = "Test Body Content";

        _emailServiceMock
            .Setup(e => e.SendAsync(to, subject, body, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Network error"));

        // Act
        var result = await _plugin.SendEmailAsync(to, subject, body);

        // Assert
        Assert.Contains("Error sending email", result);
        Assert.Contains("Network error", result);
    }

    [Fact]
    public void DraftEmail_ReturnsFormattedDraft()
    {
        // Arrange
        var to = "recipient@example.com";
        var subject = "Meeting Reminder";
        var body = "Don't forget about our meeting tomorrow.";

        // Act
        var result = _plugin.DraftEmail(to, subject, body);

        // Assert
        Assert.Contains("Email Draft", result);
        Assert.Contains($"To: {to}", result);
        Assert.Contains($"Subject: {subject}", result);
        Assert.Contains(body, result);
        Assert.Contains("draft", result.ToLower());
    }

    [Fact]
    public void Constructor_WithNullEmailService_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new EmailPlugin(null!, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new EmailPlugin(_emailServiceMock.Object, null!));
    }
}
