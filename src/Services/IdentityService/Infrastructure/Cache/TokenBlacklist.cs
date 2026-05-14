using IdentityService.Application.Abstractions;
using StackExchange.Redis;

namespace IdentityService.Infrastructure.Cache;

public sealed class TokenBlacklist(IConnectionMultiplexer redis) : ITokenBlacklist
{
    private readonly IDatabase _db = redis.GetDatabase();

    public async Task RevokeAsync(string jti, TimeSpan expiresIn, CancellationToken cancellationToken = default) =>
        await _db.StringSetAsync($"token:blacklist:{jti}", "1", expiresIn);

    public async Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default) =>
        await _db.KeyExistsAsync($"token:blacklist:{jti}");
}
