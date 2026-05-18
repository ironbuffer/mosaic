using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mosaic.Domain.Entities.Scraping;

namespace Mosaic.Infrastructure.Persistence.Configurations.Scrape;

public sealed class ScrapeRunConfiguration : IEntityTypeConfiguration<ScrapeRun>
{
    public void Configure(EntityTypeBuilder<ScrapeRun> builder)
    {
        builder.ToTable("ScrapeRuns");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Status)
            .HasConversion<int>();

        builder.Property(r => r.LastError)
            .HasMaxLength(4000);

        builder.HasOne(r => r.Source)
            .WithMany()
            .HasForeignKey(r => r.SourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.SourceId, r.StartedAt })
            .IsDescending(false, true);

        builder.HasIndex(r => r.Status);
    }
}
