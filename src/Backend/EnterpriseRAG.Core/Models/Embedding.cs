using Pgvector;

namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Represents a vector embedding for a document chunk.
/// Uses pgvector for similarity search.
/// </summary>
public class Embedding : BaseEntity
{
    /// <summary>
    /// Foreign key to the document chunk this embedding represents.
    /// </summary>
    public Guid DocumentChunkId { get; set; }

    /// <summary>
    /// The vector embedding (1536 dimensions for text-embedding-3-small).
    /// </summary>
    public Vector Vector { get; set; } = default!;

    /// <summary>
    /// Navigation property to the document chunk.
    /// </summary>
    public DocumentChunk DocumentChunk { get; set; } = null!;
}
