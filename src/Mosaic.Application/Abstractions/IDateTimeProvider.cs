namespace Mosaic.Application.Abstractions;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
