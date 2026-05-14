using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ApplicationService.Infrastructure.Persistence;

public sealed class ApplicationReadDbContextFactory : IDesignTimeDbContextFactory<ApplicationReadDbContext>
{
    public ApplicationReadDbContext CreateDbContext(string[] args)
    {
        var opts = new DbContextOptionsBuilder<ApplicationReadDbContext>()
            .UseNpgsql("Host=localhost;Database=application_service_db;Username=applycore;Password=dev")
            .Options;
        return new ApplicationReadDbContext(opts);
    }
}
