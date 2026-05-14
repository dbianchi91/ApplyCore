using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DisbursementService.Infrastructure.Persistence;

public sealed class DisbursementReadDbContextFactory : IDesignTimeDbContextFactory<DisbursementReadDbContext>
{
    public DisbursementReadDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<DisbursementReadDbContext>()
            .UseNpgsql("Host=localhost;Database=disbursement_service_db;Username=applycore;Password=dev")
            .Options;
        return new DisbursementReadDbContext(options);
    }
}
