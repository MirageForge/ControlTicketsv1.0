using ControlTickets.UI.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ControlTickets.UI;

public static class UiServiceExtensions
{
    public static IServiceCollection AddControlTicketsUI(this IServiceCollection services)
    {
        services.AddScoped<DescargaArchivos>();
        return services;
    }
}