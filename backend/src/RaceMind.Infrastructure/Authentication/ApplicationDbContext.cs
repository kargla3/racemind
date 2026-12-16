using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RaceMind.Infrastructure.Persistence;

namespace RaceMind.Infrastructure.Authentication;

public sealed class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ActivityEntity> Activities => Set<ActivityEntity>();

    public DbSet<GarminCredentialEntity> GarminCredentials => Set<GarminCredentialEntity>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ActivityEntity>(entity =>
        {
            entity.ToTable("activities");
            entity.HasKey(activity => activity.Id);
            entity.HasIndex(activity => new
            {
                activity.UserId,
                activity.StartedAtUtc,
                activity.ActivityKey
            });
            entity.HasIndex(activity => new { activity.UserId, activity.ActivityKey }).IsUnique();
            entity.Property(activity => activity.PayloadJson).HasColumnType("jsonb").IsRequired();
            entity.HasOne(activity => activity.User)
                .WithMany()
                .HasForeignKey(activity => activity.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<GarminCredentialEntity>(entity =>
        {
            entity.ToTable("garmin_credentials");
            entity.HasKey(credential => credential.UserId);
            entity.Property(credential => credential.EncryptedApiKey).IsRequired();
            entity.Property(credential => credential.CredentialVersion).HasMaxLength(36).IsRequired();
            entity.HasOne(credential => credential.User)
                .WithOne()
                .HasForeignKey<GarminCredentialEntity>(credential => credential.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

    }
}

