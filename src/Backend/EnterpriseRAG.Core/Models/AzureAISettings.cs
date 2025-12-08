namespace EnterpriseRAG.Core.Models;

/// <summary>
/// Configuration settings for Azure AI Foundry services.
/// </summary>
public class AzureAISettings
{
    /// <summary>
    /// Configuration section name in appsettings.
    /// </summary>
    public const string SectionName = "AzureAI";

    /// <summary>
    /// Azure AI Foundry endpoint URL.
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// API key for Azure AI Foundry.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Chat completion deployment name (e.g., gpt-4o, gpt-5.1-chat).
    /// Defaults to empty - must be set via configuration or environment variable.
    /// </summary>
    public string ChatDeploymentName { get; set; } = string.Empty;

    /// <summary>
    /// Embedding model deployment name (e.g., text-embedding-3-small).
    /// Defaults to empty - must be set via configuration or environment variable.
    /// </summary>
    public string EmbeddingDeploymentName { get; set; } = string.Empty;

    /// <summary>
    /// Indicates whether Azure AI is properly configured.
    /// </summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Endpoint) && !string.IsNullOrWhiteSpace(ApiKey);
}
