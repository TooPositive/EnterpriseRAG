using EnterpriseRAG.Core.Models;

namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Interface for email service operations.
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Send an email message.
    /// </summary>
    /// <param name="to">Recipient email address.</param>
    /// <param name="subject">Email subject line.</param>
    /// <param name="body">Email body content.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Result of the email send operation.</returns>
    Task<EmailResult> SendAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default);
}
