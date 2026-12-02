using ControlTickets.Core.Abstractions;
using ControlTickets.Core.Entities;
using ControlTickets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ControlTickets.Infrastructure.Services;

public class CatalogoService(IDbContextFactory<TicketsDbContext> factory) : ICatalogoService
{
    public async Task<List<Categoria>> ObtenerCategoriasAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Categorias.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(ct);
    }

    public async Task<List<Prioridad>> ObtenerPrioridadesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Prioridades.AsNoTracking().OrderBy(p => p.Orden).ToListAsync(ct);
    }

    public async Task<List<CanalOrigen>> ObtenerCanalesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Canales.AsNoTracking().OrderByDescending(c => c.EsFormal).ThenBy(c => c.Nombre).ToListAsync(ct);
    }
}