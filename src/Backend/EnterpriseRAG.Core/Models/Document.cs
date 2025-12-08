namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Represents a document uploaded for RAG processing.
/// </summary>
public class Document : BaseEntity
{
    /// <summary>
    /// Title of the document.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Full content of the document.
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Original filename of the uploaded document.
    /// </summary>
    public string? FileName { get; set; }

    /// <summary>
    /// MIME type of the document (e.g., "application/pdf", "text/plain").
    /// </summary>
    public string? MimeType { get; set; }

    /// <summary>
    /// Processing status of the document.
    /// </summary>
    public DocumentStatus Status { get; set; } = DocumentStatus.Pending;

    /// <summary>
    /// Navigation property to document chunks.
    /// </summary>
    public ICollection<DocumentChunk> Chunks { get; set; } = new List<DocumentChunk>();
}

/// <summary>
/// Status of document processing.
/// </summary>
public enum DocumentStatus
{
    /// <summary>Document is pending processing.</summary>
    Pending = 0,

    /// <summary>Document is currently being processed.</summary>
    Processing = 1,

    /// <summary>Document has been processed and is ready for querying.</summary>
    Ready = 2,

    /// <summary>An error occurred during processing.</summary>
    Error = 3
}
