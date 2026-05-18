using Mosaic.Domain.Common;

namespace Mosaic.Domain.Entities.Scraping;

public sealed class Source : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string Cron { get; set; } = string.Empty;
    public string ParserKey { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTime? LastSuccessfulRun { get; set; }
    public string? Description { get; set; }
}
