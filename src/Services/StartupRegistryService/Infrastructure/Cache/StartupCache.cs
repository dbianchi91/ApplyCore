using System.Text.Json;
using StackExchange.Redis;
using StartupRegistryService.Application.Abstractions;
using StartupRegistryService.Application.Queries.GetStartup;

namespace StartupRegistryService.Infrastructure.Cache;

public sealed class StartupCache(IConnectionMultiplexer redis) : IStartupCache
{
    private readonly IDatabase _db = redis.GetDatabase();
    private static string Key(Guid id) => $"startup:{id}:profile";

    public async Task<StartupDto?> GetAsync(Guid startupId, CancellationToken cancellationToken = default)
    {
        var value = await _db.StringGetAsync(Key(startupId));
        return value.IsNullOrEmpty ? null : JsonSerializer.Deserialize<StartupDto>(value!);
    }

    public async Task SetAsync(StartupDto dto, CancellationToken cancellationToken = default) =>
        await _db.StringSetAsync(Key(dto.Id), JsonSerializer.Serialize(dto), TimeSpan.FromMinutes(5));

    public async Task InvalidateAsync(Guid startupId, CancellationToken cancellationToken = default) =>
        await _db.KeyDeleteAsync(Key(startupId));
}
