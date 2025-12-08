namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Represents a chunk of a document for embedding and retrieval.
/// </summary>
public class DocumentChunk : BaseEntity
{
    /// <summary>
    /// Foreign key to the parent document.
    /// </summary>
    public Guid DocumentId { get; set; }

    /// <summary>
    /// Zero-based index of this chunk within the document.
    /// </summary>
    public int ChunkIndex { get; set; }

    /// <summary>
    /// Text content of this chunk.
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Estimated token count for this chunk.
    /// </summary>
    public int TokenCount { get; set; }

    /// <summary>
    /// Navigation property to parent document.
    /// </summary>
    public Document Document { get; set; } = null!;

    /// <summary>
    /// Navigation property to the embedding for this chunk.
    /// </summary>
    public Embedding? Embedding { get; set; }
}
