using Microsoft.EntityFrameworkCore;

namespace Mosaic.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    private const string AppConfigurationNamespace =
        "Mosaic.Infrastructure.Persistence.Configurations.App";

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AppDbContext).Assembly,
            t => t.Namespace == AppConfigurationNamespace);

        modelBuilder.ApplyEntityBaseConventions();
    }
}
