using EnterpriseRAG.Core.Interfaces;
using EnterpriseRAG.Core.Models;
using EnterpriseRAG.Infrastructure.Persistence;
using EnterpriseRAG.Infrastructure.Redis;
using EnterpriseRAG.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace EnterpriseRAG.Infrastructure;

/// <summary>
/// Dependency injection configuration for Infrastructure layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Add infrastructure services to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration instance.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configure PostgreSQL with pgvector
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("PostgreSQL connection string 'Postgres' not found.");

        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.UseVector();
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);
            });
        });

        // Register repositories
        services.AddScoped<IVectorRepository, VectorRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();

        // Register mock services for external integrations
        // These can be swapped with real implementations via configuration
        services.AddScoped<IEmailService, MockEmailService>();
        services.AddScoped<ICalendarService, MockCalendarService>();
        services.AddScoped<ISearchService, MockSearchService>();

        // Configure Redis
        services.AddRedisServices(configuration);

        return services;
    }

    /// <summary>
    /// Add Redis services to the service collection.
    /// </summary>
    private static IServiceCollection AddRedisServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind Redis settings
        var redisSection = configuration.GetSection(RedisSettings.SectionName);
        services.Configure<RedisSettings>(options =>
        {
            options.ConnectionString = redisSection.GetValue<string>("ConnectionString") ?? "localhost:6379";
            options.DefaultDatabase = redisSection.GetValue<int>("DefaultDatabase");
            options.DefaultExpiry = redisSection.GetValue<TimeSpan?>("DefaultExpiry") ?? TimeSpan.FromHours(1);
            options.KeyPrefix = redisSection.GetValue<string>("KeyPrefix") ?? "rag:";
            options.ConnectTimeout = redisSection.GetValue<int?>("ConnectTimeout") ?? 5000;
            options.AbortOnConnectFail = redisSection.GetValue<bool>("AbortOnConnectFail");
        });

        // Register Redis connection multiplexer as singleton
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<RedisSettings>>().Value;
            var logger = sp.GetRequiredService<ILogger<IConnectionMultiplexer>>();

            // Build connection string with options
            var redisConnectionString = configuration.GetConnectionString("Redis")
                ?? settings.ConnectionString;

            var configOptions = ConfigurationOptions.Parse(redisConnectionString);
            configOptions.AbortOnConnectFail = settings.AbortOnConnectFail;
            configOptions.ConnectTimeout = settings.ConnectTimeout;
            configOptions.DefaultDatabase = settings.DefaultDatabase;

            logger.LogInformation(
                "Connecting to Redis at {Endpoints}, Database: {Database}",
                string.Join(",", configOptions.EndPoints),
                settings.DefaultDatabase);

            try
            {
                var connection = ConnectionMultiplexer.Connect(configOptions);
                logger.LogInformation("Successfully connected to Redis");
                return connection;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex,
                    "Failed to connect to Redis at {Endpoints}. Cache features will be unavailable.",
                    string.Join(",", configOptions.EndPoints));
                throw;
            }
        });

        // Register Redis cache service
        services.AddSingleton<ICacheService, RedisCacheService>();

        return services;
    }
}
