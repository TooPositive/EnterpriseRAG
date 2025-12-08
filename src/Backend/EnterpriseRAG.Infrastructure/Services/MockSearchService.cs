using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Logging;

namespace EnterpriseRAG.Infrastructure.Services;

/// <summary>
/// Mock implementation of ISearchService for development and testing.
/// Returns canned responses based on keywords in the query.
/// </summary>
public class MockSearchService : ISearchService
{
    private readonly ILogger<MockSearchService> _logger;
    private readonly Random _random = new();

    // Canned search results by category
    private static readonly Dictionary<string, List<SearchResult>> CannedResults = new(StringComparer.OrdinalIgnoreCase)
    {
        ["dotnet"] = new()
        {
            new SearchResult(
                Title: ".NET | Free. Cross-platform. Open Source.",
                Url: "https://dotnet.microsoft.com/",
                Snippet: "Free. Cross-platform. Open source. A developer platform for building all your apps."),
            new SearchResult(
                Title: ".NET 8 - What's New | Microsoft Learn",
                Url: "https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-8",
                Snippet: ".NET 8 is the latest LTS release with performance improvements, container optimizations, and new APIs."),
            new SearchResult(
                Title: "GitHub - dotnet/runtime: .NET runtime and libraries",
                Url: "https://github.com/dotnet/runtime",
                Snippet: ".NET is a cross-platform runtime for cloud, mobile, desktop, and IoT apps.")
        },
        ["semantic kernel"] = new()
        {
            new SearchResult(
                Title: "Semantic Kernel | Microsoft Learn",
                Url: "https://learn.microsoft.com/en-us/semantic-kernel/overview/",
                Snippet: "Semantic Kernel is an SDK that integrates Large Language Models (LLMs) like OpenAI, Azure OpenAI, and Hugging Face."),
            new SearchResult(
                Title: "GitHub - microsoft/semantic-kernel",
                Url: "https://github.com/microsoft/semantic-kernel",
                Snippet: "Integrate cutting-edge LLM technology quickly and easily into your apps with Semantic Kernel."),
            new SearchResult(
                Title: "Semantic Kernel Plugins - Microsoft Learn",
                Url: "https://learn.microsoft.com/en-us/semantic-kernel/agents/plugins/",
                Snippet: "Learn how to extend AI applications with plugins for function calling and tool use.")
        },
        ["rag"] = new()
        {
            new SearchResult(
                Title: "What is RAG? Retrieval-Augmented Generation Explained",
                Url: "https://www.pinecone.io/learn/retrieval-augmented-generation/",
                Snippet: "RAG combines retrieval systems with generative AI to provide accurate, up-to-date responses."),
            new SearchResult(
                Title: "Building RAG Applications with Azure AI",
                Url: "https://learn.microsoft.com/en-us/azure/ai-services/openai/concepts/retrieval-augmented-generation",
                Snippet: "Learn how to implement RAG patterns using Azure OpenAI and vector databases."),
            new SearchResult(
                Title: "pgvector - Vector Similarity Search for PostgreSQL",
                Url: "https://github.com/pgvector/pgvector",
                Snippet: "Open-source vector similarity search for Postgres with support for exact and approximate nearest neighbor search.")
        },
        ["azure"] = new()
        {
            new SearchResult(
                Title: "Azure AI Services | Microsoft Azure",
                Url: "https://azure.microsoft.com/en-us/products/ai-services",
                Snippet: "Build intelligent applications with Azure AI services including OpenAI, Cognitive Services, and Machine Learning."),
            new SearchResult(
                Title: "Azure OpenAI Service - Microsoft Azure",
                Url: "https://azure.microsoft.com/en-us/products/ai-services/openai-service",
                Snippet: "Apply advanced coding and language models to a variety of use cases with Azure OpenAI Service."),
            new SearchResult(
                Title: "Azure AI Foundry | Microsoft Azure",
                Url: "https://azure.microsoft.com/en-us/products/ai-foundry",
                Snippet: "Build, evaluate, and deploy generative AI solutions with Azure AI Foundry.")
        },
        ["angular"] = new()
        {
            new SearchResult(
                Title: "Angular - The modern web developer's platform",
                Url: "https://angular.io/",
                Snippet: "Angular is a platform for building mobile and desktop web applications."),
            new SearchResult(
                Title: "Angular 18 - What's New | Angular Blog",
                Url: "https://blog.angular.io/angular-v18-is-now-available",
                Snippet: "Angular 18 introduces zoneless change detection, improved hydration, and new control flow syntax."),
            new SearchResult(
                Title: "Angular Material - UI Component Library",
                Url: "https://material.angular.io/",
                Snippet: "Material Design components for Angular applications.")
        }
    };

    // Default results when no keyword matches
    private static readonly List<SearchResult> DefaultResults = new()
    {
        new SearchResult(
            Title: "Enterprise Software Development Best Practices",
            Url: "https://example.com/enterprise-best-practices",
            Snippet: "Learn about enterprise software architecture patterns, security best practices, and scalability considerations."),
        new SearchResult(
            Title: "Building AI-Powered Applications in 2024",
            Url: "https://example.com/ai-applications-2024",
            Snippet: "A comprehensive guide to integrating AI capabilities into modern software applications."),
        new SearchResult(
            Title: "Cloud Architecture Patterns - Microsoft Learn",
            Url: "https://learn.microsoft.com/en-us/azure/architecture/patterns/",
            Snippet: "Design patterns useful for building reliable, scalable, secure applications in the cloud.")
    };

    public MockSearchService(ILogger<MockSearchService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<List<SearchResult>> SearchAsync(
        string query,
        int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return new List<SearchResult>();
        }

        // Simulate network delay (200-600ms like a real search)
        var delay = _random.Next(200, 601);
        await Task.Delay(delay, cancellationToken);

        // Find matching canned results based on keywords
        var results = new List<SearchResult>();
        var queryLower = query.ToLowerInvariant();

        foreach (var (keyword, cannedResults) in CannedResults)
        {
            if (queryLower.Contains(keyword.ToLowerInvariant()))
            {
                results.AddRange(cannedResults);
            }
        }

        // If no keyword matches, use default results
        if (results.Count == 0)
        {
            results.AddRange(DefaultResults);
        }

        // Limit and deduplicate results
        var finalResults = results
            .DistinctBy(r => r.Url)
            .Take(maxResults)
            .ToList();

        _logger.LogInformation(
            "[MOCK SEARCH] Query '{Query}' returned {Count} results. Simulated delay: {Delay}ms",
            query,
            finalResults.Count,
            delay);

        return finalResults;
    }
}
