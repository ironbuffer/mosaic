using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Mosaic.Application.Abstractions;
using Mosaic.Infrastructure.Persistence;
using Mosaic.Infrastructure.Persistence.Interceptors;
using Mosaic.Infrastructure.Services;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        if (!services.Any(d => d.ServiceType == typeof(ICurrentUser)))
        {
            services.AddScoped<ICurrentUser, AnonymousCurrentUser>();
        }

        services.AddScoped<AuditingSaveChangesInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            options.UseSqlServer(configuration.GetConnectionString("App"));
            options.AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services.AddDbContext<ScrapeDbContext>((sp, options) =>
        {
            options.UseSqlServer(configuration.GetConnectionString("Scrape"));
            options.AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        return services;
    }
}
