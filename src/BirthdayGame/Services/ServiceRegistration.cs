using Microsoft.Extensions.DependencyInjection;

namespace BirthdayGame.Services;

public static class ServiceRegistration
{
    public static IServiceCollection AddBirthdayGame(this IServiceCollection services)
    {
        services.AddScoped<BrowserStorage>();
        services.AddScoped<GameService>();
        services.AddScoped<ContentService>();
        services.AddScoped<SoundService>();
        return services;
    }
}
