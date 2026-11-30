using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Portal";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ConnectionStrings__Portal (Npgsql-format) eller DATABASE_URL (postgres://..., fx Coolifys interne URL).
        var raw = configuration.GetConnectionString(ConnectionStringName)
            ?? configuration["DATABASE_URL"]
            ?? throw new InvalidOperationException(
                $"Mangler database: sæt env ConnectionStrings__{ConnectionStringName} eller DATABASE_URL.");
        var connectionString = ConnectionStrings.ToNpgsql(raw);

        services.AddDbContext<PortalDbContext>(o => o.UseNpgsql(connectionString, npgsql => npgsql.EnableRetryOnFailure()));
        services.AddHostedService<DatabaseMigrator>();
        services.AddHealthChecks().AddDbContextCheck<PortalDbContext>("database", tags: ["ready"]);
        return services;
    }
}
