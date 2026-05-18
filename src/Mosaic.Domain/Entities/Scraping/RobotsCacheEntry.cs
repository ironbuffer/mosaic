using Mosaic.Domain.Common;

namespace Mosaic.Domain.Entities.Scraping;

public sealed class RobotsCacheEntry : EntityBase
{
    public string Host { get; set; } = string.Empty;
    public string RawContent { get; set; } = string.Empty;
    public DateTime FetchedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int? CrawlDelaySeconds { get; set; }
    public string DisallowPathsJson { get; set; } = "[]";
}
