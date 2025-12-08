using EnterpriseRAG.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseRAG.Infrastructure.Persistence;

/// <summary>
/// Entity Framework Core database context for the Enterprise RAG application.
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the AppDbContext.
    /// </summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Documents uploaded for RAG processing.
    /// </summary>
    public DbSet<Document> Documents => Set<Document>();

    /// <summary>
    /// Document chunks for embedding and retrieval.
    /// </summary>
    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();

    /// <summary>
    /// Vector embeddings for document chunks.
    /// </summary>
    public DbSet<Embedding> Embeddings => Set<Embedding>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Enable pgvector extension
        modelBuilder.HasPostgresExtension("vector");

        // Configure Document entity
        modelBuilder.Entity<Document>(entity =>
        {
            entity.ToTable("documents");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                  .HasColumnName("id");

            entity.Property(e => e.Title)
                  .HasColumnName("title")
                  .HasMaxLength(500)
                  .IsRequired();

            entity.Property(e => e.Content)
                  .HasColumnName("content")
                  .IsRequired();

            entity.Property(e => e.FileName)
                  .HasColumnName("file_name")
                  .HasMaxLength(255);

            entity.Property(e => e.MimeType)
                  .HasColumnName("mime_type")
                  .HasMaxLength(100);

            entity.Property(e => e.Status)
                  .HasColumnName("status")
                  .HasConversion<string>()
                  .HasMaxLength(20)
                  .IsRequired();

            entity.Property(e => e.CreatedAt)
                  .HasColumnName("created_at")
                  .IsRequired();

            entity.Property(e => e.UpdatedAt)
                  .HasColumnName("updated_at");

            // Index for status filtering
            entity.HasIndex(e => e.Status)
                  .HasDatabaseName("ix_documents_status");
        });

        // Configure DocumentChunk entity
        modelBuilder.Entity<DocumentChunk>(entity =>
        {
            entity.ToTable("document_chunks");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                  .HasColumnName("id");

            entity.Property(e => e.DocumentId)
                  .HasColumnName("document_id")
                  .IsRequired();

            entity.Property(e => e.ChunkIndex)
                  .HasColumnName("chunk_index")
                  .IsRequired();

            entity.Property(e => e.Content)
                  .HasColumnName("content")
                  .IsRequired();

            entity.Property(e => e.TokenCount)
                  .HasColumnName("token_count")
                  .IsRequired();

            entity.Property(e => e.CreatedAt)
                  .HasColumnName("created_at")
                  .IsRequired();

            entity.Property(e => e.UpdatedAt)
                  .HasColumnName("updated_at");

            // Foreign key relationship
            entity.HasOne(e => e.Document)
                  .WithMany(d => d.Chunks)
                  .HasForeignKey(e => e.DocumentId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Composite index for efficient chunk retrieval
            entity.HasIndex(e => new { e.DocumentId, e.ChunkIndex })
                  .HasDatabaseName("ix_document_chunks_document_index")
                  .IsUnique();
        });

        // Configure Embedding entity
        modelBuilder.Entity<Embedding>(entity =>
        {
            entity.ToTable("embeddings");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                  .HasColumnName("id");

            entity.Property(e => e.DocumentChunkId)
                  .HasColumnName("document_chunk_id")
                  .IsRequired();

            // pgvector column - 1536 dimensions for text-embedding-3-small
            entity.Property(e => e.Vector)
                  .HasColumnName("vector")
                  .HasColumnType("vector(1536)")
                  .IsRequired();

            entity.Property(e => e.CreatedAt)
                  .HasColumnName("created_at")
                  .IsRequired();

            entity.Property(e => e.UpdatedAt)
                  .HasColumnName("updated_at");

            // Foreign key relationship (one-to-one)
            entity.HasOne(e => e.DocumentChunk)
                  .WithOne(dc => dc.Embedding)
                  .HasForeignKey<Embedding>(e => e.DocumentChunkId)
                  .OnDelete(DeleteBehavior.Cascade);

            // HNSW index for fast vector similarity search
            entity.HasIndex(e => e.Vector)
                  .HasDatabaseName("ix_embeddings_vector")
                  .HasMethod("hnsw")
                  .HasOperators("vector_cosine_ops");
        });
    }
}
