using System.ComponentModel;
using System.Text.Json;
using EnterpriseRAG.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace EnterpriseRAG.AI.Plugins;

/// <summary>
/// Semantic Kernel plugin for email operations.
/// Provides email sending functionality to the AI assistant.
/// </summary>
public class EmailPlugin
{
    private readonly IEmailService _emailService;
    private readonly ILogger<EmailPlugin> _logger;

    public EmailPlugin(
        IEmailService emailService,
        ILogger<EmailPlugin> logger)
    {
        _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Send an email to the specified recipient.
    /// Use this function when the user asks to send an email or communicate with someone via email.
    /// </summary>
    /// <param name="to">The recipient's email address.</param>
    /// <param name="subject">The email subject line.</param>
    /// <param name="body">The email body content.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A confirmation message indicating whether the email was sent successfully.</returns>
    [KernelFunction("send_email")]
    [Description("Send an email to someone. Use this when the user wants to send an email, communicate with someone, or share information via email.")]
    public async Task<string> SendEmailAsync(
        [Description("The recipient's email address (e.g., john@company.com)")] string to,
        [Description("The email subject line - should be clear and descriptive")] string subject,
        [Description("The email body content - the main message to send")] string body,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(to))
        {
            return "Error: Recipient email address is required.";
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            return "Error: Email subject is required.";
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return "Error: Email body is required.";
        }

        _logger.LogInformation(
            "Email plugin sending email to {To} with subject '{Subject}'",
            to,
            subject);

        try
        {
            var result = await _emailService.SendAsync(to, subject, body, cancellationToken);

            if (result.Success)
            {
                _logger.LogInformation(
                    "Email sent successfully. MessageId: {MessageId}",
                    result.MessageId);

                return $"Email sent successfully to {to}. Message ID: {result.MessageId}";
            }
            else
            {
                _logger.LogWarning(
                    "Email send failed. Error: {Error}",
                    result.Error);

                return $"Failed to send email: {result.Error}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email to {To}", to);
            return $"Error sending email: {ex.Message}";
        }
    }

    /// <summary>
    /// Draft an email message without sending it.
    /// Use this when the user wants to review or edit an email before sending.
    /// </summary>
    /// <param name="to">The recipient's email address.</param>
    /// <param name="subject">The email subject line.</param>
    /// <param name="body">The email body content.</param>
    /// <returns>A formatted preview of the drafted email.</returns>
    [KernelFunction("draft_email")]
    [Description("Create a draft email for review without sending it. Use this when the user wants to see what an email would look like before sending.")]
    public string DraftEmail(
        [Description("The recipient's email address")] string to,
        [Description("The email subject line")] string subject,
        [Description("The email body content")] string body)
    {
        _logger.LogInformation("Email plugin drafting email to {To}", to);

        var draft = new
        {
            To = to,
            Subject = subject,
            Body = body,
            Status = "Draft - Not Sent"
        };

        return $"""
            --- Email Draft ---
            To: {to}
            Subject: {subject}

            {body}

            ---
            This is a draft. Say "send it" or "send the email" to send this message.
            """;
    }
}
