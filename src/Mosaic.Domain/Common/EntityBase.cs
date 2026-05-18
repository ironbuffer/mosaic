namespace Mosaic.Domain.Common;

public abstract class EntityBase
{
    public long Id { get; set; }
    public Guid Key { get; set; }
    public DateTime Created { get; set; }
    public long? CreatedById { get; set; }
    public DateTime? Modified { get; set; }
    public long? ModifiedById { get; set; }
    public DateTime? Deleted { get; set; }
    public long? DeletedById { get; set; }
}
