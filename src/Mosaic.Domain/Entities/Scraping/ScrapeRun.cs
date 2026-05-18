using Mosaic.Domain.Common;
using Mosaic.Domain.Enums;

namespace Mosaic.Domain.Entities.Scraping;

public sealed class ScrapeRun : EntityBase
{
    public long SourceId { get; set; }
    public Source? Source { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }

    public int ItemsFetched { get; set; }
    public int ItemsNew { get; set; }
    public int ItemsDuplicate { get; set; }
    public int ErrorCount { get; set; }

    public ScrapeRunStatus Status { get; set; }
    public string? LastError { get; set; }
}
