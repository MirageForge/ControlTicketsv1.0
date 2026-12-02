using ControlTickets.Core.Abstractions;
using ControlTickets.Infrastructure.Csv;
using ControlTickets.Infrastructure.Data;
using ControlTickets.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ControlTickets.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddControlTicketsInfrastructure(
        this IServiceCollection services, string rutaBaseDatos)
    {
        // DbContextFactory (no DbContext scoped): recomendado en Blazor Server, donde un circuito
        // vive mucho tiempo y las operaciones de UI pueden solaparse.
        services.AddDbContextFactory<TicketsDbContext>(o => o.UseSqlite($"Data Source={rutaBaseDatos}"));

        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ICatalogoService, CatalogoService>();
        services.AddScoped<IImportadorCsv, ImportadorCsv>();
        services.AddSingleton<IExportadorCsv, ExportadorCsv>();
        return services;
    }
}