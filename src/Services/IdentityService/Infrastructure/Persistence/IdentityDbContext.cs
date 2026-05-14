using IdentityService.Domain.Aggregates;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Persistence;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("users");
            b.HasKey(u => u.Id);
            b.Property(u => u.Id).ValueGeneratedNever();
            b.OwnsOne(u => u.Email, e => e.Property(v => v.Value)
                .HasColumnName("email").HasMaxLength(320).IsRequired());
            b.Property(u => u.PasswordHash).HasColumnName("password_hash").IsRequired();
            b.Property(u => u.Role).HasColumnName("role").HasMaxLength(50).IsRequired();
            b.Property(u => u.CreatedAt).HasColumnName("created_at");
            b.HasIndex("email").IsUnique();
            b.Ignore(u => u.DomainEvents);
            b.Ignore(u => u.Version);
        });
    }
}
