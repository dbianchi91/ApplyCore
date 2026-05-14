using IdentityService.Domain.Aggregates;

namespace IdentityService.Application.Abstractions;

public interface IJwtTokenGenerator
{
    string Generate(User user);
}
