using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Infrastructure.Persistence;
using Stjaerspil.Portal.Infrastructure.Sms;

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
        services.AddScoped<IPortalDbContext>(sp => sp.GetRequiredService<PortalDbContext>());
        services.AddHostedService<DatabaseMigrator>();
        services.AddHostedService<RetentionService>();
        services.AddHealthChecks().AddDbContextCheck<PortalDbContext>("database", tags: ["ready"]);

        services.AddDataProtection()
            .SetApplicationName("stjaerspillet")
            .PersistKeysToDbContext<PortalDbContext>();

        services.Configure<LoginOptions>(configuration.GetSection(LoginOptions.SectionName));
        services.Configure<SmsOptions>(configuration.GetSection(SmsOptions.SectionName));
        services.Configure<Application.Content.ContentOptions>(configuration.GetSection(Application.Content.ContentOptions.SectionName));
        services.Configure<Application.Play.PlayOptions>(configuration.GetSection(Application.Play.PlayOptions.SectionName));
        services.Configure<InmobileOptions>(configuration.GetSection(InmobileOptions.SectionName));

        var provider = configuration[$"{SmsOptions.SectionName}:Provider"] ?? "Fake";
        if (string.Equals(provider, "Inmobile", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<ISmsGateway, InmobileSmsGateway>(c => c.Timeout = TimeSpan.FromSeconds(15));
        }
        else
        {
            services.AddSingleton<FakeSmsGateway>();
            services.AddSingleton<ISmsGateway>(sp => sp.GetRequiredService<FakeSmsGateway>());
        }

        return services;
    }
}
