using Microsoft.EntityFrameworkCore;
using Mosaic.Domain.Entities.Scraping;

namespace Mosaic.Infrastructure.Persistence;

public sealed class ScrapeDbContext : DbContext
{
    private const string ScrapeConfigurationNamespace =
        "Mosaic.Infrastructure.Persistence.Configurations.Scrape";

    public ScrapeDbContext(DbContextOptions<ScrapeDbContext> options)
        : base(options)
    {
    }

    public DbSet<Source> Sources => Set<Source>();
    public DbSet<ScrapeRun> ScrapeRuns => Set<ScrapeRun>();
    public DbSet<ScrapedArticle> ScrapedArticles => Set<ScrapedArticle>();
    public DbSet<RobotsCacheEntry> RobotsCache => Set<RobotsCacheEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ScrapeDbContext).Assembly,
            t => t.Namespace == ScrapeConfigurationNamespace);

        modelBuilder.ApplyEntityBaseConventions();
    }
}
