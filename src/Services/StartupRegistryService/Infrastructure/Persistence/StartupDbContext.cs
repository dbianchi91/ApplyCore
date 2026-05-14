using Microsoft.EntityFrameworkCore;
using StartupRegistryService.Domain.Aggregates;

namespace StartupRegistryService.Infrastructure.Persistence;

public sealed class StartupDbContext(DbContextOptions<StartupDbContext> options) : DbContext(options)
{
    public DbSet<Startup> Startups => Set<Startup>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Startup>(b =>
        {
            b.ToTable("startups");
            b.HasKey(s => s.Id);
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.LegalName).HasColumnName("legal_name").HasMaxLength(255).IsRequired();
            b.OwnsOne(s => s.VatNumber, v =>
                v.Property(x => x.Value).HasColumnName("vat_number").HasMaxLength(15).IsRequired());
            b.Property(s => s.IncorporationDate).HasColumnName("incorporation_date");
            b.Property(s => s.Status).HasColumnName("status")
                .HasConversion<string>().HasMaxLength(50);
            b.Property(s => s.CreatedAt).HasColumnName("created_at");
            b.HasIndex("vat_number").IsUnique();
            b.Ignore(s => s.DomainEvents);
            b.Ignore(s => s.Version);
        });
    }
}
