using Microsoft.Extensions.DependencyInjection;
using Stjaerspil.Portal.Application.Accounts;
using Stjaerspil.Portal.Application.Content;
using Stjaerspil.Portal.Application.Login;
using Stjaerspil.Portal.Application.Play;

namespace Stjaerspil.Portal.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<LoginService>();
        services.AddScoped<SessionService>();
        services.AddScoped<ProfileService>();
        services.AddScoped<AccountService>();
        services.AddScoped<ContentService>();
        services.AddScoped<AdminNoticeService>();
        services.AddScoped<SavedStateService>();
        services.AddScoped<ShowcaseService>();
        services.AddScoped<ScoreService>();
        services.AddScoped<StarService>();
        services.AddScoped<RoundService>();
        services.AddScoped<VisitService>();
        services.AddScoped<Admin.AdminService>();
        return services;
    }
}
