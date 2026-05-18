using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mosaic.Domain.Entities.Scraping;

namespace Mosaic.Infrastructure.Persistence.Configurations.Scrape;

public sealed class SourceConfiguration : IEntityTypeConfiguration<Source>
{
    public void Configure(EntityTypeBuilder<Source> builder)
    {
        builder.ToTable("Sources");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(s => s.Host)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(s => s.BaseUrl)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(s => s.Cron)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.ParserKey)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Description)
            .HasMaxLength(2000);

        builder.HasIndex(s => s.Name).IsUnique();
        builder.HasIndex(s => s.Host);
        builder.HasIndex(s => s.ParserKey);
    }
}
