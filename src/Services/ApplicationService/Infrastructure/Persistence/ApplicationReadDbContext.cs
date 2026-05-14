using Microsoft.EntityFrameworkCore;

namespace ApplicationService.Infrastructure.Persistence;

public sealed class ApplicationReadDbContext(DbContextOptions<ApplicationReadDbContext> options)
    : DbContext(options)
{
    public DbSet<ApplicationReadModel> Applications => Set<ApplicationReadModel>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApplicationReadModel>(b =>
        {
            b.ToTable("applications");
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).ValueGeneratedNever();
            b.Property(a => a.StartupId).HasColumnName("startup_id");
            b.Property(a => a.ProgramId).HasColumnName("program_id");
            b.Property(a => a.RequestedAmount).HasColumnName("requested_amount").HasPrecision(15, 2);
            b.Property(a => a.ApprovedAmount).HasColumnName("approved_amount").HasPrecision(15, 2);
            b.Property(a => a.Status).HasColumnName("status").HasMaxLength(50);
            b.Property(a => a.SubmittedAt).HasColumnName("submitted_at");
            b.Property(a => a.Version).HasColumnName("version").IsConcurrencyToken();
        });
    }
}
