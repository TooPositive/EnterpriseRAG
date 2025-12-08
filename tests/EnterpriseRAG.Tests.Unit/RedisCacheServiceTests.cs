using EnterpriseRAG.Core.Models;
using EnterpriseRAG.Infrastructure.Redis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using StackExchange.Redis;
using System.Text.Json;

namespace EnterpriseRAG.Tests.Unit;

public class RedisCacheServiceTests
{
    private readonly Mock<IConnectionMultiplexer> _redisMock;
    private readonly Mock<IDatabase> _databaseMock;
    private readonly Mock<ILogger<RedisCacheService>> _loggerMock;
    private readonly RedisSettings _settings;
    private readonly RedisCacheService _cacheService;

    public RedisCacheServiceTests()
    {
        _redisMock = new Mock<IConnectionMultiplexer>();
        _databaseMock = new Mock<IDatabase>();
        _loggerMock = new Mock<ILogger<RedisCacheService>>();

        _settings = new RedisSettings
        {
            ConnectionString = "localhost:6379",
            DefaultDatabase = 0,
            DefaultExpiry = TimeSpan.FromHours(1),
            KeyPrefix = "test:"
        };

        _redisMock
            .Setup(r => r.GetDatabase(It.IsAny<int>(), It.IsAny<object>()))
            .Returns(_databaseMock.Object);

        _cacheService = new RedisCacheService(
            _redisMock.Object,
            Options.Create(_settings),
            _loggerMock.Object);
    }

    [Fact]
    public async Task GetAsync_WithExistingKey_ReturnsDeserializedValue()
    {
        // Arrange
        var key = "test-key";
        var value = new TestCacheItem("test-value", 42);
        var serialized = JsonSerializer.Serialize(value, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        _databaseMock
            .Setup(d => d.StringGetAsync(It.Is<RedisKey>(k => k == $"{_settings.KeyPrefix}{key}"), It.IsAny<CommandFlags>()))
            .ReturnsAsync(serialized);

        // Act
        var result = await _cacheService.GetAsync<TestCacheItem>(key);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(value.Name, result.Name);
        Assert.Equal(value.Count, result.Count);
    }

    [Fact]
    public async Task GetAsync_WithNonExistingKey_ReturnsNull()
    {
        // Arrange
        var key = "non-existing-key";

        _databaseMock
            .Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisValue.Null);

        // Act
        var result = await _cacheService.GetAsync<TestCacheItem>(key);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task SetAsync_StoresSerializedValue()
    {
        // Arrange
        var key = "test-key";
        var value = new TestCacheItem("test-value", 42);
        var expiry = TimeSpan.FromMinutes(30);

        _databaseMock
            .Setup(d => d.StringSetAsync(
                It.Is<RedisKey>(k => k == $"{_settings.KeyPrefix}{key}"),
                It.IsAny<RedisValue>(),
                It.Is<TimeSpan?>(t => t == expiry),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        // Act
        await _cacheService.SetAsync(key, value, expiry);

        // Assert
        _databaseMock.Verify(d => d.StringSetAsync(
            It.Is<RedisKey>(k => k == $"{_settings.KeyPrefix}{key}"),
            It.IsAny<RedisValue>(),
            It.Is<TimeSpan?>(t => t == expiry),
            It.IsAny<bool>(),
            It.IsAny<When>(),
            It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task SetAsync_WithoutExpiry_UsesDefaultExpiry()
    {
        // Arrange
        var key = "test-key";
        var value = new TestCacheItem("test-value", 42);

        _databaseMock
            .Setup(d => d.StringSetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.Is<TimeSpan?>(t => t == _settings.DefaultExpiry),
                It.IsAny<bool>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        // Act
        await _cacheService.SetAsync(key, value);

        // Assert
        _databaseMock.Verify(d => d.StringSetAsync(
            It.IsAny<RedisKey>(),
            It.IsAny<RedisValue>(),
            It.Is<TimeSpan?>(t => t == _settings.DefaultExpiry),
            It.IsAny<bool>(),
            It.IsAny<When>(),
            It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task RemoveAsync_DeletesKey()
    {
        // Arrange
        var key = "test-key";

        _databaseMock
            .Setup(d => d.KeyDeleteAsync(It.Is<RedisKey>(k => k == $"{_settings.KeyPrefix}{key}"), It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        // Act
        await _cacheService.RemoveAsync(key);

        // Assert
        _databaseMock.Verify(d => d.KeyDeleteAsync(
            It.Is<RedisKey>(k => k == $"{_settings.KeyPrefix}{key}"),
            It.IsAny<CommandFlags>()), Times.Once);
    }

    [Fact]
    public async Task ExistsAsync_WithExistingKey_ReturnsTrue()
    {
        // Arrange
        var key = "existing-key";

        _databaseMock
            .Setup(d => d.KeyExistsAsync(It.Is<RedisKey>(k => k == $"{_settings.KeyPrefix}{key}"), It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        // Act
        var result = await _cacheService.ExistsAsync(key);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task ExistsAsync_WithNonExistingKey_ReturnsFalse()
    {
        // Arrange
        var key = "non-existing-key";

        _databaseMock
            .Setup(d => d.KeyExistsAsync(It.Is<RedisKey>(k => k == $"{_settings.KeyPrefix}{key}"), It.IsAny<CommandFlags>()))
            .ReturnsAsync(false);

        // Act
        var result = await _cacheService.ExistsAsync(key);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task IsHealthyAsync_WhenConnected_ReturnsTrue()
    {
        // Arrange
        _databaseMock
            .Setup(d => d.PingAsync(It.IsAny<CommandFlags>()))
            .ReturnsAsync(TimeSpan.FromMilliseconds(10));

        // Act
        var result = await _cacheService.IsHealthyAsync();

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task IsHealthyAsync_WhenPingThrows_ReturnsFalse()
    {
        // Arrange
        _databaseMock
            .Setup(d => d.PingAsync(It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection failed"));

        // Act
        var result = await _cacheService.IsHealthyAsync();

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task GetAsync_WithException_ReturnsNull()
    {
        // Arrange
        var key = "test-key";

        _databaseMock
            .Setup(d => d.StringGetAsync(It.IsAny<RedisKey>(), It.IsAny<CommandFlags>()))
            .ThrowsAsync(new RedisConnectionException(ConnectionFailureType.UnableToConnect, "Connection failed"));

        // Act
        var result = await _cacheService.GetAsync<TestCacheItem>(key);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void Constructor_ThrowsOnNullRedis()
    {
        // Assert
        Assert.Throws<ArgumentNullException>(() =>
            new RedisCacheService(null!, Options.Create(_settings), _loggerMock.Object));
    }

    [Fact]
    public void Constructor_ThrowsOnNullSettings()
    {
        // Assert
        Assert.Throws<ArgumentNullException>(() =>
            new RedisCacheService(_redisMock.Object, null!, _loggerMock.Object));
    }

    [Fact]
    public void Constructor_ThrowsOnNullLogger()
    {
        // Assert
        Assert.Throws<ArgumentNullException>(() =>
            new RedisCacheService(_redisMock.Object, Options.Create(_settings), null!));
    }

    private record TestCacheItem(string Name, int Count);
}
