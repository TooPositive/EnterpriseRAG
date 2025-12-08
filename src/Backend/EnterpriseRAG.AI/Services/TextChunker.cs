using System.Text;
using System.Text.RegularExpressions;
using EnterpriseRAG.Core.Interfaces;

namespace EnterpriseRAG.AI.Services;

/// <summary>
/// Markdown-aware text chunker optimized for RAG with OpenAI text-embedding-3-small.
///
/// <para><b>Chunking Strategy Design Decisions:</b></para>
///
/// <para><b>1. Default Chunk Size: 400 tokens</b></para>
/// <para>
/// Research shows 400 tokens achieves optimal recall (88.1-89.5%) for RAG applications.
/// Smaller chunks (128-256 tokens) work better for fact-based queries but lose context.
/// Larger chunks (512-1024 tokens) are better for analytical queries but dilute relevance.
/// 400 tokens provides the best balance for enterprise Q&amp;A use cases.
/// </para>
/// <para>References:</para>
/// <list type="bullet">
///   <item>LlamaIndex chunking evaluation study (2024)</item>
///   <item>Pinecone "Chunking Strategies for LLM Applications"</item>
///   <item>Unstructured.io "Chunking for RAG: best practices"</item>
/// </list>
///
/// <para><b>2. Default Overlap: 80 tokens (20%)</b></para>
/// <para>
/// Industry best practice recommends 10-20% overlap to preserve context at chunk boundaries.
/// 20% overlap ensures important information spanning chunk boundaries is not lost.
/// </para>
///
/// <para><b>3. Markdown-Aware Section Headers</b></para>
/// <para>
/// Each chunk is prefixed with its section hierarchy (e.g., "[Handbook > PTO > Accrual]").
/// This significantly improves semantic search relevance by providing context to embeddings.
/// Without section context, chunks like "30 days" have no meaning; with context, the embedding
/// understands it relates to "PTO accrual policy".
/// </para>
///
/// <para><b>4. Sentence-Level Splitting</b></para>
/// <para>
/// Chunks are split at sentence boundaries (not mid-sentence) to preserve semantic coherence.
/// This prevents cutting off ideas mid-way, which degrades embedding quality.
/// </para>
///
/// <para><b>Expected Relevance Scores with text-embedding-3-small:</b></para>
/// <para>
/// text-embedding-3-small produces LOWER cosine similarity scores than older ada-002 model.
/// This is by design - the newer model uses vector space differently but provides better
/// semantic matching quality despite lower absolute scores.
/// </para>
/// <list type="bullet">
///   <item>text-embedding-ada-002: 0.75-0.85 typical for good matches</item>
///   <item>text-embedding-3-small: 0.3-0.6 typical for good matches (0.5+ is excellent)</item>
/// </list>
/// <para>
/// A score of 0.53 with text-embedding-3-small is equivalent to ~0.80 with ada-002.
/// </para>
/// <para>References:</para>
/// <list type="bullet">
///   <item>OpenAI Community: "Reduced Cosine Similarity with text-embedding-3-small"</item>
///   <item>Microsoft Kernel Memory Issue #372: Different similarity results</item>
///   <item>S-Anand: "Embeddings Similarity Threshold" analysis</item>
/// </list>
/// </summary>
public partial class TextChunker : ITextChunker
{
    /// <summary>
    /// Approximate characters per token for English text.
    /// OpenAI models average ~4 characters per token for English.
    /// This is used for token count estimation without calling the tokenizer.
    /// </summary>
    private const double CharsPerToken = 4.0;

    /// <summary>
    /// Compiled regex for matching Markdown headers (h1-h6).
    /// Used to parse document structure and build section hierarchy.
    /// </summary>
    [GeneratedRegex(@"^(#{1,6})\s+(.+)$", RegexOptions.Multiline)]
    private static partial Regex HeaderRegex();

    /// <inheritdoc />
    /// <remarks>
    /// Default parameters are research-backed optimal values:
    /// - 400 tokens: Best recall (88.1-89.5%) per LlamaIndex study
    /// - 80 tokens overlap (20%): Industry standard for context preservation
    /// </remarks>
    public IReadOnlyList<TextChunk> ChunkText(string text, int maxTokensPerChunk = 400, int overlapTokens = 80)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<TextChunk>();
        }

        var chunks = new List<TextChunk>();
        var maxCharsPerChunk = (int)(maxTokensPerChunk * CharsPerToken);

        // Parse document into sections with their headers
        var sections = ParseMarkdownSections(text);

        var chunkIndex = 0;
        foreach (var section in sections)
        {
            // Create context prefix from section hierarchy
            var contextPrefix = BuildContextPrefix(section.HeaderHierarchy);

            // Chunk the section content
            var sectionChunks = ChunkSectionContent(
                section.Content,
                contextPrefix,
                maxCharsPerChunk,
                (int)(overlapTokens * CharsPerToken));

            foreach (var chunkContent in sectionChunks)
            {
                var trimmed = chunkContent.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed))
                {
                    chunks.Add(new TextChunk(
                        Content: trimmed,
                        Index: chunkIndex++,
                        TokenCount: EstimateTokenCount(trimmed)
                    ));
                }
            }
        }

        return chunks;
    }

    /// <summary>
    /// Parse markdown text into sections with their header hierarchy.
    /// </summary>
    private static List<MarkdownSection> ParseMarkdownSections(string text)
    {
        var sections = new List<MarkdownSection>();
        var lines = text.Split('\n');
        var currentHeaders = new string[6]; // h1-h6
        var currentContent = new StringBuilder();

        foreach (var line in lines)
        {
            var headerMatch = HeaderRegex().Match(line);
            if (headerMatch.Success)
            {
                // Save previous section if has content
                if (currentContent.Length > 0)
                {
                    sections.Add(new MarkdownSection(
                        HeaderHierarchy: currentHeaders.Where(h => h != null).ToList(),
                        Content: currentContent.ToString()
                    ));
                    currentContent.Clear();
                }

                // Update header hierarchy
                var level = headerMatch.Groups[1].Value.Length;
                var headerText = headerMatch.Groups[2].Value.Trim();

                // Set this level and clear all lower levels
                currentHeaders[level - 1] = headerText;
                for (int i = level; i < 6; i++)
                {
                    currentHeaders[i] = null!;
                }

                // Add header line to content
                currentContent.AppendLine(line);
            }
            else
            {
                currentContent.AppendLine(line);
            }
        }

        // Add final section
        if (currentContent.Length > 0)
        {
            sections.Add(new MarkdownSection(
                HeaderHierarchy: currentHeaders.Where(h => h != null).ToList(),
                Content: currentContent.ToString()
            ));
        }

        return sections;
    }

    /// <summary>
    /// Build a context prefix from the header hierarchy.
    /// Example: "[Employee Handbook > Time Off and Leave > Paid Time Off (PTO)]"
    /// </summary>
    private static string BuildContextPrefix(List<string> headers)
    {
        if (headers.Count == 0)
            return string.Empty;

        return $"[{string.Join(" > ", headers)}]\n\n";
    }

    /// <summary>
    /// Chunk section content while preserving the context prefix.
    /// </summary>
    private static List<string> ChunkSectionContent(
        string content,
        string contextPrefix,
        int maxChars,
        int overlapChars)
    {
        var chunks = new List<string>();
        var prefixLength = contextPrefix.Length;
        var effectiveMaxChars = maxChars - prefixLength;

        if (effectiveMaxChars <= 100)
        {
            // Context too long, skip prefix for this section
            effectiveMaxChars = maxChars;
            contextPrefix = string.Empty;
        }

        // If content fits in one chunk, return it with prefix
        if (content.Length <= effectiveMaxChars)
        {
            chunks.Add(contextPrefix + content.Trim());
            return chunks;
        }

        // Split by sentences for cleaner boundaries
        var sentences = SplitIntoSentences(content);
        var currentChunk = new StringBuilder();

        foreach (var sentence in sentences)
        {
            // If this sentence alone exceeds max, split it
            if (sentence.Length > effectiveMaxChars)
            {
                // Save current chunk first
                if (currentChunk.Length > 0)
                {
                    chunks.Add(contextPrefix + currentChunk.ToString().Trim());
                    currentChunk.Clear();
                }

                // Split long sentence by words
                var words = sentence.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var word in words)
                {
                    if (currentChunk.Length + word.Length + 1 > effectiveMaxChars)
                    {
                        chunks.Add(contextPrefix + currentChunk.ToString().Trim());
                        currentChunk.Clear();
                    }
                    if (currentChunk.Length > 0) currentChunk.Append(' ');
                    currentChunk.Append(word);
                }
                continue;
            }

            // Check if adding this sentence exceeds limit
            if (currentChunk.Length + sentence.Length > effectiveMaxChars && currentChunk.Length > 0)
            {
                chunks.Add(contextPrefix + currentChunk.ToString().Trim());

                // Start new chunk with overlap
                var overlapText = GetOverlapText(currentChunk.ToString(), overlapChars);
                currentChunk.Clear();
                if (!string.IsNullOrEmpty(overlapText))
                {
                    currentChunk.Append(overlapText);
                }
            }

            currentChunk.Append(sentence);
        }

        // Add remaining content
        if (currentChunk.Length > 0)
        {
            chunks.Add(contextPrefix + currentChunk.ToString().Trim());
        }

        return chunks;
    }

    private static List<string> SplitIntoSentences(string text)
    {
        var sentences = new List<string>();
        var current = new StringBuilder();

        for (int i = 0; i < text.Length; i++)
        {
            current.Append(text[i]);

            if (IsSentenceEnding(text, i))
            {
                sentences.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            sentences.Add(current.ToString());
        }

        return sentences;
    }

    private static bool IsSentenceEnding(string text, int index)
    {
        var c = text[index];

        if (c == '\n')
            return true;

        if (c == '.' || c == '!' || c == '?')
        {
            if (index + 1 >= text.Length)
                return true;

            var nextChar = text[index + 1];
            return char.IsWhiteSpace(nextChar) || nextChar == '\n' || nextChar == '"' || nextChar == '\'';
        }

        return false;
    }

    private static string GetOverlapText(string text, int maxChars)
    {
        if (string.IsNullOrEmpty(text) || maxChars <= 0)
            return string.Empty;

        if (text.Length <= maxChars)
            return text;

        var startIndex = text.Length - maxChars;

        // Try to start at a sentence boundary
        for (int i = startIndex; i < Math.Min(startIndex + 100, text.Length); i++)
        {
            if ((text[i] == '.' || text[i] == '!' || text[i] == '?') && i + 1 < text.Length)
            {
                return text[(i + 1)..].TrimStart();
            }
        }

        // Try word boundary
        for (int i = startIndex; i < Math.Min(startIndex + 50, text.Length); i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                return text[(i + 1)..].TrimStart();
            }
        }

        return text[startIndex..];
    }

    private static int EstimateTokenCount(string text)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        return (int)Math.Ceiling(text.Length / CharsPerToken);
    }

    private record MarkdownSection(List<string> HeaderHierarchy, string Content);
}
