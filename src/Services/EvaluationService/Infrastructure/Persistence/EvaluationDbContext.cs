using EvaluationService.Domain.Aggregates;
using EvaluationService.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace EvaluationService.Infrastructure.Persistence;

public sealed class EvaluationDbContext(DbContextOptions<EvaluationDbContext> options)
    : DbContext(options)
{
    public DbSet<EvaluationCase> EvaluationCases => Set<EvaluationCase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EvaluationCase>(b =>
        {
            b.ToTable("evaluation_cases");
            b.HasKey(e => e.Id);
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.ApplicationId).HasColumnName("application_id");
            b.Property(e => e.Outcome).HasColumnName("outcome")
                .HasConversion<string>().HasMaxLength(50);
            b.Property(e => e.Score).HasColumnName("score").HasPrecision(5, 2);
            b.Property(e => e.ApprovedAmount).HasColumnName("approved_amount").HasPrecision(15, 2);
            b.Property(e => e.RejectionReason).HasColumnName("rejection_reason");
            b.Property(e => e.CreatedAt).HasColumnName("created_at");
            b.Property(e => e.CompletedAt).HasColumnName("completed_at");
            b.Ignore(e => e.DomainEvents);
            b.Ignore(e => e.Version);
        });
    }
}
