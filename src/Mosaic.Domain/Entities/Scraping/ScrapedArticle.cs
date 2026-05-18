using Mosaic.Domain.Common;

namespace Mosaic.Domain.Entities.Scraping;

public sealed class ScrapedArticle : EntityBase
{
    public long SourceId { get; set; }
    public Source? Source { get; set; }

    public long ScrapeRunId { get; set; }
    public ScrapeRun? ScrapeRun { get; set; }

    public string Url { get; set; } = string.Empty;
    public string CanonicalUrl { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime? PublishedAt { get; set; }

    public string ContentHash { get; set; } = string.Empty;
    public string CanonicalUrlHash { get; set; } = string.Empty;
    public string TitleLedeHash { get; set; } = string.Empty;
}
