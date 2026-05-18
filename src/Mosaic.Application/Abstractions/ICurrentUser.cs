namespace Mosaic.Application.Abstractions;

public interface ICurrentUser
{
    long? UserId { get; }
    bool IsAuthenticated { get; }
}
