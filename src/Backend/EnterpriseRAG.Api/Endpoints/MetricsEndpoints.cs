using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EnterpriseRAG.Api.Endpoints;

/// <summary>
/// Endpoints for metrics and health monitoring.
/// </summary>
public static class MetricsEndpoints
{
    /// <summary>
    /// Map metrics-related endpoints.
    /// </summary>
    public static void MapMetricsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/metrics")
            .WithTags("Metrics")
            .WithOpenApi();

        group.MapGet("/cache", GetCacheMetrics)
            .WithName("GetCacheMetrics")
            .WithDescription("Get semantic cache performance metrics")
            .Produces<CacheMetrics>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status503ServiceUnavailable);
    }

    /// <summary>
    /// Map health check endpoints.
    /// </summary>
    public static void MapHealthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/health")
            .WithTags("Health")
            .WithOpenApi();

        group.MapGet("/redis", CheckRedisHealth)
            .WithName("CheckRedisHealth")
            .WithDescription("Check Redis connection health")
            .Produces<RedisHealthResponse>(StatusCodes.Status200OK)
            .Produces<RedisHealthResponse>(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<Results<Ok<CacheMetrics>, StatusCodeHttpResult>> GetCacheMetrics(
        ISemanticCache semanticCache,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            var metrics = await semanticCache.GetMetricsAsync(cancellationToken);
            logger.LogInformation(
                "Cache metrics retrieved. HitRate: {HitRate:P2}, TotalQueries: {TotalQueries}, CostSavings: ${CostSavings:F2}",
                metrics.HitRate,
                metrics.TotalQueries,
                metrics.EstimatedCostSavings);

            return TypedResults.Ok(metrics);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to retrieve cache metrics");
            return TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static async Task<Results<Ok<RedisHealthResponse>, StatusCodeHttpResult>> CheckRedisHealth(
        ICacheService cacheService,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            var isHealthy = await cacheService.IsHealthyAsync(cancellationToken);
            var response = new RedisHealthResponse(
                Status: isHealthy ? "Healthy" : "Degraded",
                IsConnected: isHealthy,
                Timestamp: DateTime.UtcNow);

            if (isHealthy)
            {
                logger.LogDebug("Redis health check: Healthy");
                return TypedResults.Ok(response);
            }
            else
            {
                logger.LogWarning("Redis health check: Degraded");
                return TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Redis health check failed");
            // Note: We return 503 without body because TypedResults doesn't support
            // returning both Ok and StatusCode with same type. The error is logged.
            return TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    }
}

/// <summary>
/// Response model for Redis health check.
/// </summary>
public record RedisHealthResponse(
    string Status,
    bool IsConnected,
    DateTime Timestamp,
    string? Error = null);
