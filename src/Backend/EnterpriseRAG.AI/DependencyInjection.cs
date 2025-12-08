using EnterpriseRAG.AI.Cache;
using EnterpriseRAG.AI.Plugins;
using EnterpriseRAG.AI.Services;
using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;

namespace EnterpriseRAG.AI;

/// <summary>
/// Dependency injection configuration for AI layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Add AI services to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration instance.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddAIServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind Azure AI settings from configuration
        services.Configure<AzureAISettings>(
            configuration.GetSection(AzureAISettings.SectionName));

        // Bind Cache settings from configuration
        services.Configure<CacheSettings>(
            configuration.GetSection(CacheSettings.SectionName));

        // Bind Evaluation settings from configuration
        services.Configure<EvaluationSettings>(
            configuration.GetSection(EvaluationSettings.SectionName));

        // Register Semantic Kernel
        services.AddSemanticKernel(configuration);

        // Register core AI services
        services.AddScoped<IEmbeddingService, EmbeddingService>();
        services.AddScoped<ITextChunker, TextChunker>();

        // Register UI generator service
        services.AddScoped<IUIGenerator, UIGenerator>();

        // Register plugins (scoped so they can track state per request)
        services.AddScoped<RAGPlugin>();
        services.AddScoped<EmailPlugin>();
        services.AddScoped<CalendarPlugin>();
        services.AddScoped<SearchPlugin>();
        services.AddScoped<UIPlugin>();

        // Register document ingestion service
        services.AddScoped<IDocumentIngestionService, DocumentIngestionService>();

        // Register semantic cache service (depends on ICacheService from Infrastructure)
        services.AddScoped<ISemanticCache, SemanticCacheService>();

        // Register chat orchestrator (depends on RAGPlugin and SemanticCache)
        services.AddScoped<IChatService, ChatOrchestrator>();

        // Register evaluation services
        services.AddScoped<IEvaluationService, EvaluationService>();
        services.AddScoped<IGroundTruthLoader, GroundTruthLoader>();

        return services;
    }

    private static IServiceCollection AddSemanticKernel(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Build kernel with Azure OpenAI services if configured
        services.AddTransient(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<Kernel>>();
            var currentSettings = sp.GetRequiredService<IOptions<AzureAISettings>>().Value;

            var builder = Kernel.CreateBuilder();

            if (currentSettings.IsConfigured)
            {
                logger.LogInformation(
                    "Configuring Semantic Kernel with Azure AI Foundry. Endpoint: {Endpoint}, Chat: {ChatModel}, Embedding: {EmbeddingModel}",
                    currentSettings.Endpoint,
                    currentSettings.ChatDeploymentName,
                    currentSettings.EmbeddingDeploymentName);

                // Add Azure OpenAI Chat Completion
                builder.AddAzureOpenAIChatCompletion(
                    deploymentName: currentSettings.ChatDeploymentName,
                    endpoint: currentSettings.Endpoint,
                    apiKey: currentSettings.ApiKey);

                // Add Azure OpenAI Text Embedding Generation
                #pragma warning disable SKEXP0010
                builder.AddAzureOpenAITextEmbeddingGeneration(
                    deploymentName: currentSettings.EmbeddingDeploymentName,
                    endpoint: currentSettings.Endpoint,
                    apiKey: currentSettings.ApiKey);
                #pragma warning restore SKEXP0010
            }
            else
            {
                logger.LogWarning(
                    "Azure AI not configured. Semantic Kernel will run in mock mode. " +
                    "Set AzureAI:Endpoint and AzureAI:ApiKey to enable AI services.");
            }

            return builder.Build();
        });

        return services;
    }
}
