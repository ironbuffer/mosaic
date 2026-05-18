using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mosaic.Domain.Entities.Scraping;

namespace Mosaic.Infrastructure.Persistence.Configurations.Scrape;

public sealed class RobotsCacheEntryConfiguration : IEntityTypeConfiguration<RobotsCacheEntry>
{
    public void Configure(EntityTypeBuilder<RobotsCacheEntry> builder)
    {
        builder.ToTable("RobotsCache");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Host)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(r => r.RawContent)
            .IsRequired();

        builder.Property(r => r.DisallowPathsJson)
            .IsRequired();

        builder.HasIndex(r => r.Host)
            .IsUnique()
            .HasFilter("[Deleted] IS NULL");
    }
}
