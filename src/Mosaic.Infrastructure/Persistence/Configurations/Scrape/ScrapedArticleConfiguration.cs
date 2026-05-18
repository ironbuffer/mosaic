using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Mosaic.Domain.Entities.Scraping;

namespace Mosaic.Infrastructure.Persistence.Configurations.Scrape;

public sealed class ScrapedArticleConfiguration : IEntityTypeConfiguration<ScrapedArticle>
{
    public void Configure(EntityTypeBuilder<ScrapedArticle> builder)
    {
        builder.ToTable("ScrapedArticles");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Url)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(a => a.CanonicalUrl)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(a => a.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.Body)
            .IsRequired();

        builder.Property(a => a.ContentHash)
            .IsRequired()
            .HasMaxLength(64)
            .IsFixedLength();

        builder.Property(a => a.CanonicalUrlHash)
            .IsRequired()
            .HasMaxLength(64)
            .IsFixedLength();

        builder.Property(a => a.TitleLedeHash)
            .IsRequired()
            .HasMaxLength(64)
            .IsFixedLength();

        builder.HasOne(a => a.Source)
            .WithMany()
            .HasForeignKey(a => a.SourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.ScrapeRun)
            .WithMany()
            .HasForeignKey(a => a.ScrapeRunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.ContentHash)
            .IsUnique()
            .HasFilter("[Deleted] IS NULL");

        builder.HasIndex(a => a.CanonicalUrlHash)
            .IsUnique()
            .HasFilter("[Deleted] IS NULL");

        builder.HasIndex(a => a.TitleLedeHash)
            .IsUnique()
            .HasFilter("[Deleted] IS NULL");

        builder.HasIndex(a => new { a.SourceId, a.PublishedAt })
            .IsDescending(false, true);
    }
}
