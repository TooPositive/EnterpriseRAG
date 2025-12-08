using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace EnterpriseRAG.Infrastructure.Persistence;

/// <summary>
/// Repository for vector storage and similarity search using pgvector.
/// </summary>
public class VectorRepository : IVectorRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<VectorRepository> _logger;

    /// <summary>
    /// Initializes a new instance of the VectorRepository.
    /// </summary>
    public VectorRepository(AppDbContext context, ILogger<VectorRepository> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<List<SourceDocument>> SearchSimilarAsync(
        float[] queryEmbedding,
        int topK = 5,
        CancellationToken cancellationToken = default)
    {
        if (queryEmbedding == null || queryEmbedding.Length == 0)
        {
            throw new ArgumentException("Query embedding cannot be null or empty.", nameof(queryEmbedding));
        }

        try
        {
            var queryVector = new Vector(queryEmbedding);

            // Use pgvector's cosine distance for similarity search
            // Cosine distance = 1 - cosine similarity
            // So we order by distance ascending (smaller distance = more similar)
            var results = await _context.Embeddings
                .Include(e => e.DocumentChunk)
                    .ThenInclude(dc => dc.Document)
                .Select(e => new
                {
                    Embedding = e,
                    Distance = e.Vector.CosineDistance(queryVector)
                })
                .OrderBy(x => x.Distance)
                .Take(topK)
                .ToListAsync(cancellationToken);

            _logger.LogDebug("Vector search returned {ResultCount} results for topK={TopK}", results.Count, topK);

            return results.Select(r => new SourceDocument(
                Id: r.Embedding.DocumentChunk.Id.ToString(),
                Title: r.Embedding.DocumentChunk.Document.Title,
                Snippet: TruncateContent(r.Embedding.DocumentChunk.Content, 500),
                RelevanceScore: 1.0 - r.Distance  // Convert distance to similarity score
            )).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during vector similarity search with topK={TopK}", topK);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task StoreDocumentAsync(
        string id,
        string title,
        string content,
        float[] embedding,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Document ID cannot be null or empty.", nameof(id));
        }

        if (embedding == null || embedding.Length == 0)
        {
            throw new ArgumentException("Embedding cannot be null or empty.", nameof(embedding));
        }

        // Parse the ID or create a new GUID
        var documentId = Guid.TryParse(id, out var parsedId) ? parsedId : Guid.NewGuid();

        // Check if document already exists
        var existingDocument = await _context.Documents
            .FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);

        if (existingDocument == null)
        {
            // Create new document with a single chunk
            var document = new Document
            {
                Id = documentId,
                Title = title,
                Content = content,
                Status = DocumentStatus.Ready
            };

            var chunk = new DocumentChunk
            {
                DocumentId = document.Id,
                ChunkIndex = 0,
                Content = content,
                TokenCount = EstimateTokenCount(content)
            };

            var embeddingEntity = new Embedding
            {
                DocumentChunkId = chunk.Id,
                Vector = new Vector(embedding)
            };

            document.Chunks.Add(chunk);

            _context.Documents.Add(document);
            _context.Embeddings.Add(embeddingEntity);
        }
        else
        {
            // Update existing document
            existingDocument.Title = title;
            existingDocument.Content = content;
            existingDocument.UpdatedAt = DateTimeOffset.UtcNow;

            // Update or create chunk
            var existingChunk = await _context.DocumentChunks
                .Include(c => c.Embedding)
                .FirstOrDefaultAsync(c => c.DocumentId == documentId && c.ChunkIndex == 0, cancellationToken);

            if (existingChunk != null)
            {
                existingChunk.Content = content;
                existingChunk.TokenCount = EstimateTokenCount(content);
                existingChunk.UpdatedAt = DateTimeOffset.UtcNow;

                if (existingChunk.Embedding != null)
                {
                    existingChunk.Embedding.Vector = new Vector(embedding);
                    existingChunk.Embedding.UpdatedAt = DateTimeOffset.UtcNow;
                }
                else
                {
                    var newEmbedding = new Embedding
                    {
                        DocumentChunkId = existingChunk.Id,
                        Vector = new Vector(embedding)
                    };
                    _context.Embeddings.Add(newEmbedding);
                }
            }
            else
            {
                var newChunk = new DocumentChunk
                {
                    DocumentId = documentId,
                    ChunkIndex = 0,
                    Content = content,
                    TokenCount = EstimateTokenCount(content)
                };

                var newEmbedding = new Embedding
                {
                    DocumentChunkId = newChunk.Id,
                    Vector = new Vector(embedding)
                };

                _context.DocumentChunks.Add(newChunk);
                _context.Embeddings.Add(newEmbedding);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Stores an embedding for an existing document chunk.
    /// </summary>
    public async Task StoreEmbeddingAsync(
        Guid documentChunkId,
        float[] embedding,
        CancellationToken cancellationToken = default)
    {
        if (embedding == null || embedding.Length == 0)
        {
            throw new ArgumentException("Embedding cannot be null or empty.", nameof(embedding));
        }

        try
        {
            var existingEmbedding = await _context.Embeddings
                .FirstOrDefaultAsync(e => e.DocumentChunkId == documentChunkId, cancellationToken);

            if (existingEmbedding != null)
            {
                existingEmbedding.Vector = new Vector(embedding);
                existingEmbedding.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                var newEmbedding = new Embedding
                {
                    DocumentChunkId = documentChunkId,
                    Vector = new Vector(embedding)
                };
                _context.Embeddings.Add(newEmbedding);
            }

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogDebug("Stored embedding for chunk {ChunkId}", documentChunkId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error storing embedding for chunk {ChunkId}", documentChunkId);
            throw;
        }
    }

    /// <summary>
    /// Searches for similar document chunks and returns them with similarity scores.
    /// </summary>
    public async Task<List<(DocumentChunk Chunk, double Similarity)>> SearchSimilarChunksAsync(
        float[] queryEmbedding,
        int topK = 5,
        double threshold = 0.0,
        CancellationToken cancellationToken = default)
    {
        if (queryEmbedding == null || queryEmbedding.Length == 0)
        {
            throw new ArgumentException("Query embedding cannot be null or empty.", nameof(queryEmbedding));
        }

        var queryVector = new Vector(queryEmbedding);

        var results = await _context.Embeddings
            .Include(e => e.DocumentChunk)
                .ThenInclude(dc => dc.Document)
            .Select(e => new
            {
                e.DocumentChunk,
                Distance = e.Vector.CosineDistance(queryVector)
            })
            .Where(x => (1.0 - x.Distance) >= threshold)
            .OrderBy(x => x.Distance)
            .Take(topK)
            .ToListAsync(cancellationToken);

        return results.Select(r => (r.DocumentChunk, 1.0 - r.Distance)).ToList();
    }

    private static string TruncateContent(string content, int maxLength)
    {
        if (string.IsNullOrEmpty(content) || content.Length <= maxLength)
        {
            return content;
        }

        return content[..(maxLength - 3)] + "...";
    }

    private static int EstimateTokenCount(string content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return 0;
        }

        // Rough estimate: ~4 characters per token for English text
        return (int)Math.Ceiling(content.Length / 4.0);
    }
}
