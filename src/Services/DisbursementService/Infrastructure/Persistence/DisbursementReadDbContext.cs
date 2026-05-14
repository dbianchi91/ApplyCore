using Microsoft.EntityFrameworkCore;

namespace DisbursementService.Infrastructure.Persistence;

public sealed class DisbursementReadDbContext(DbContextOptions<DisbursementReadDbContext> options)
    : DbContext(options)
{
    public DbSet<DisbursementReadModel> Disbursements => Set<DisbursementReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DisbursementReadModel>(b =>
        {
            b.ToTable("disbursements");
            b.HasKey(d => d.Id);
            b.Property(d => d.Id).ValueGeneratedNever();
            b.Property(d => d.ApplicationId).HasColumnName("application_id");
            b.Property(d => d.TotalAmount).HasColumnName("total_amount").HasPrecision(15, 2);
            b.Property(d => d.Status).HasColumnName("status").HasMaxLength(50);
            b.Property(d => d.CurrentTranche).HasColumnName("current_tranche");
            b.Property(d => d.InitiatedAt).HasColumnName("initiated_at");
            b.Property(d => d.CompletedAt).HasColumnName("completed_at");
        });
    }
}
