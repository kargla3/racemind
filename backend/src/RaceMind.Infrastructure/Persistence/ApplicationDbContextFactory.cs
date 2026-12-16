using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using RaceMind.Infrastructure.Authentication;

namespace RaceMind.Infrastructure.Persistence;

public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=racemind;Username=racemind;Password=development";
        DbContextOptionsBuilder<ApplicationDbContext> builder = new();
        builder.UseNpgsql(connectionString);
        return new ApplicationDbContext(builder.Options);
    }
}
