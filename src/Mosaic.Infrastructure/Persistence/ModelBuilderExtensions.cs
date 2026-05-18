using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Mosaic.Domain.Common;

namespace Mosaic.Infrastructure.Persistence;

internal static class ModelBuilderExtensions
{
    public static void ApplyEntityBaseConventions(this ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(EntityBase).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            var builder = modelBuilder.Entity(entityType.ClrType);

            builder.HasIndex(nameof(EntityBase.Key)).IsUnique();

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var deletedProperty = Expression.Property(parameter, nameof(EntityBase.Deleted));
            var nullConstant = Expression.Constant(null, typeof(DateTime?));
            var body = Expression.Equal(deletedProperty, nullConstant);
            var lambda = Expression.Lambda(body, parameter);

            builder.HasQueryFilter(lambda);
        }
    }
}
