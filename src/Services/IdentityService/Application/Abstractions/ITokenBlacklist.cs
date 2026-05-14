namespace IdentityService.Application.Abstractions;

public interface ITokenBlacklist
{
    Task RevokeAsync(string jti, TimeSpan expiresIn, CancellationToken cancellationToken = default);
    Task<bool> IsRevokedAsync(string jti, CancellationToken cancellationToken = default);
}
