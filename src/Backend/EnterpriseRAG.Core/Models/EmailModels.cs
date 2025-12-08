namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Result of an email send operation.
/// </summary>
public record EmailResult(
    bool Success,
    string MessageId,
    string? Error = null
);
