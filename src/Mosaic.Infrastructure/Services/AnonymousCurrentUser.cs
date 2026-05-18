using Mosaic.Application.Abstractions;

namespace Mosaic.Infrastructure.Services;

public sealed class AnonymousCurrentUser : ICurrentUser
{
    public long? UserId => null;
    public bool IsAuthenticated => false;
}
