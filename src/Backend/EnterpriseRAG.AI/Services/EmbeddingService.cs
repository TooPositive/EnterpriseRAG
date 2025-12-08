using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Embeddings;

namespace EnterpriseRAG.AI.Services;

/// <summary>
/// Service for generating text embeddings using Azure AI Foundry via Semantic Kernel.
/// </summary>
public class EmbeddingService : IEmbeddingService
{
    private readonly Kernel _kernel;
    private readonly AzureAISettings _settings;
    private readonly ILogger<EmbeddingService> _logger;
    private readonly bool _isMockMode;

    // Mock embedding dimension (text-embedding-3-small produces 1536 dimensions)
    private const int MockEmbeddingDimension = 1536;

    public EmbeddingService(
        Kernel kernel,
        IOptions<AzureAISettings> settings,
        ILogger<EmbeddingService> logger)
    {
        _kernel = kernel;
        _settings = settings.Value;
        _logger = logger;

        // Check if kernel has embedding service configured
        var embeddingService = _kernel.Services.GetService<ITextEmbeddingGenerationService>();
        _isMockMode = !_settings.IsConfigured || embeddingService is null;

        if (_isMockMode)
        {
            _logger.LogWarning("EmbeddingService running in MOCK mode - Azure AI not configured or embedding service not available");
        }
        else
        {
            _logger.LogInformation("EmbeddingService initialized with real embedding service");
        }
    }

    /// <inheritdoc />
    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Text cannot be null or whitespace.", nameof(text));
        }

        if (_isMockMode)
        {
            _logger.LogDebug("Generating mock embedding for text of length {Length}", text.Length);
            return GenerateMockEmbedding(text);
        }

        _logger.LogDebug("Generating real embedding for text of length {Length}", text.Length);

        try
        {
#pragma warning disable SKEXP0001
            var embeddingService = _kernel.Services.GetRequiredService<ITextEmbeddingGenerationService>();
            var embeddings = await embeddingService.GenerateEmbeddingsAsync(
                [text],
                _kernel,
                cancellationToken);
#pragma warning restore SKEXP0001

            return embeddings[0].ToArray();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate embedding for text of length {Length}", text.Length);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(
        IEnumerable<string> texts,
        CancellationToken cancellationToken = default)
    {
        var textList = texts.ToList();

        if (textList.Count == 0)
        {
            return Array.Empty<float[]>();
        }

        if (textList.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("All texts must be non-null and non-whitespace.", nameof(texts));
        }

        if (_isMockMode)
        {
            _logger.LogDebug("Generating mock embeddings for {Count} texts", textList.Count);
            return textList.Select(GenerateMockEmbedding).ToList();
        }

        _logger.LogDebug("Generating real embeddings for {Count} texts", textList.Count);

        try
        {
#pragma warning disable SKEXP0001
            var embeddingService = _kernel.Services.GetRequiredService<ITextEmbeddingGenerationService>();
            var embeddings = await embeddingService.GenerateEmbeddingsAsync(
                textList,
                _kernel,
                cancellationToken);
#pragma warning restore SKEXP0001

            return embeddings.Select(e => e.ToArray()).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate embeddings for {Count} texts", textList.Count);
            throw;
        }
    }

    /// <summary>
    /// Generate a deterministic mock embedding based on the text content.
    /// This ensures the same text always produces the same embedding for testing consistency.
    /// </summary>
    private static float[] GenerateMockEmbedding(string text)
    {
        var embedding = new float[MockEmbeddingDimension];
        var hash = text.GetHashCode();
        var random = new Random(hash);

        for (int i = 0; i < MockEmbeddingDimension; i++)
        {
            // Generate values between -1 and 1, normalized
            embedding[i] = (float)(random.NextDouble() * 2 - 1);
        }

        // Normalize the vector to unit length (common for embeddings)
        var magnitude = (float)Math.Sqrt(embedding.Sum(x => x * x));
        if (magnitude > 0)
        {
            for (int i = 0; i < MockEmbeddingDimension; i++)
            {
                embedding[i] /= magnitude;
            }
        }

        return embedding;
    }
}
