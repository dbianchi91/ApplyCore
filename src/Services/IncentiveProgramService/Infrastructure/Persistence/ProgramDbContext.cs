using IncentiveProgramService.Domain.Aggregates;
using IncentiveProgramService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace IncentiveProgramService.Infrastructure.Persistence;

public sealed class ProgramDbContext(DbContextOptions<ProgramDbContext> options) : DbContext(options)
{
    public DbSet<IncentiveProgram> Programs => Set<IncentiveProgram>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IncentiveProgram>(b =>
        {
            b.ToTable("incentive_programs");
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).ValueGeneratedNever();
            b.Property(p => p.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
            b.Property(p => p.Title).HasColumnName("title").HasMaxLength(255).IsRequired();
            b.Property(p => p.TotalBudget).HasColumnName("total_budget").HasPrecision(15, 2);
            b.Property(p => p.Deadline).HasColumnName("deadline");
            b.Property(p => p.Status).HasColumnName("status")
                .HasConversion<string>().HasMaxLength(50);
            b.Property(p => p.CreatedAt).HasColumnName("created_at");
            b.HasIndex(p => p.Code).IsUnique();
            b.Ignore(p => p.DomainEvents);
            b.Ignore(p => p.Version);
        });
    }
}
