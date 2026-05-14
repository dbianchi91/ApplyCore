using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EvaluationService.Infrastructure.Persistence;

public sealed class EvaluationDbContextFactory : IDesignTimeDbContextFactory<EvaluationDbContext>
{
    public EvaluationDbContext CreateDbContext(string[] args)
    {
        var opts = new DbContextOptionsBuilder<EvaluationDbContext>()
            .UseNpgsql("Host=localhost;Database=evaluation_service_db;Username=applycore;Password=dev")
            .Options;
        return new EvaluationDbContext(opts);
    }
}
