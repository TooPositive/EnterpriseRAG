namespace EnterpriseRAG.Core.Interfaces;

/// <summary>
/// Service for chunking text into smaller pieces for embedding and retrieval.
///
/// <para><b>Design Rationale:</b></para>
/// <para>
/// Default parameters are optimized for OpenAI text-embedding-3-small model and RAG retrieval.
/// These values are based on industry research (LlamaIndex, Pinecone, Unstructured.io studies).
/// </para>
/// </summary>
public interface ITextChunker
{
    /// <summary>
    /// Chunk text into smaller pieces suitable for embedding.
    /// </summary>
    /// <param name="text">The text to chunk.</param>
    /// <param name="maxTokensPerChunk">
    /// Maximum tokens per chunk. Default: 400 tokens.
    /// Research shows 400 tokens achieves optimal recall (88.1-89.5%) for RAG applications.
    /// Smaller chunks (128-256) work better for fact-based queries but lose context.
    /// Larger chunks (512-1024) are better for analytical queries but dilute relevance.
    /// </param>
    /// <param name="overlapTokens">
    /// Number of overlapping tokens between chunks. Default: 80 tokens (20% of chunk size).
    /// Industry best practice recommends 10-20% overlap to preserve context at boundaries.
    /// </param>
    /// <returns>List of text chunks with content, index, and token count.</returns>
    IReadOnlyList<TextChunk> ChunkText(string text, int maxTokensPerChunk = 400, int overlapTokens = 80);
}

/// <summary>
/// Represents a chunk of text with metadata for embedding and retrieval.
/// </summary>
/// <param name="Content">The text content of the chunk (may include section header context prefix).</param>
/// <param name="Index">Zero-based index of the chunk within the document.</param>
/// <param name="TokenCount">Estimated token count for the chunk (~4 chars per token for English).</param>
public record TextChunk(
    string Content,
    int Index,
    int TokenCount
);
