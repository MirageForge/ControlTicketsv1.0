using System.Globalization;
using ControlTickets.Core.Abstractions;
using ControlTickets.Core.Entities;
using ControlTickets.Core.Enums;
using ControlTickets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ControlTickets.Infrastructure.Services;

public class TicketService(IDbContextFactory<TicketsDbContext> factory) : ITicketService
{
    private static IQueryable<Ticket> Completa(TicketsDbContext db) =>
        db.Tickets
            .Include(t => t.Categoria)
            .Include(t => t.Prioridad)
            .Include(t => t.CanalOrigen);

    public async Task<List<Ticket>> ObtenerAsync(FiltroTickets filtro, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var q = Completa(db).AsNoTracking();

        if (TryRangoMes(filtro.Mes, out var desde, out var hasta))
            q = q.Where(t => t.FechaApertura >= desde && t.FechaApertura < hasta);

        if (filtro.Estatus is { } estatus)
            q = q.Where(t => t.Estatus == estatus);

        if (filtro.SoloImpactoCliente)
            q = q.Where(t => t.ImpactaClienteExterno);

        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var patron = $"%{EscaparLike(filtro.Texto.Trim())}%";
            q = q.Where(t =>
                EF.Functions.Like(t.Solicitante, patron, "\\") ||
                EF.Functions.Like(t.CodigoTicket, patron, "\\") ||
                EF.Functions.Like(t.Asunto, patron, "\\"));
        }

        return await q.OrderByDescending(t => t.FechaApertura).ThenByDescending(t => t.Id).ToListAsync(ct);
    }

    public async Task<Ticket?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await Completa(db).AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<List<string>> ObtenerMesesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var fechas = await db.Tickets.AsNoTracking().Select(t => t.FechaApertura).ToListAsync(ct);

        return fechas
            .Select(f => f.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .Distinct()
            .OrderByDescending(m => m)
            .ToList();
    }

    public async Task<Ticket> CrearAsync(Ticket ticket, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(ticket.Solicitante))
            throw new ArgumentException("El solicitante es obligatorio.", nameof(ticket));
        if (string.IsNullOrWhiteSpace(ticket.Asunto))
            throw new ArgumentException("El asunto es obligatorio.", nameof(ticket));

        ticket.Id = 0;
        ticket.Solicitante = ticket.Solicitante.Trim();
        ticket.Asunto = ticket.Asunto.Trim();
        ticket.CodigoTicket = string.IsNullOrWhiteSpace(ticket.CodigoTicket)
            ? Ticket.SinTicket
            : ticket.CodigoTicket.Trim().ToUpperInvariant();
        if (ticket.FechaApertura == default) ticket.FechaApertura = DateTime.Now;

        // Solo viajan las FK; evita que EF intente insertar o rastrear los catálogos.
        ticket.Categoria = null!;
        ticket.Prioridad = null!;
        ticket.CanalOrigen = null!;

        await using var db = await factory.CreateDbContextAsync(ct);
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync(ct);

        return await Completa(db).AsNoTracking().FirstAsync(t => t.Id == ticket.Id, ct);
    }

    public async Task<Ticket> MarcarEnProcesoAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var ticket = await Completa(db).FirstOrDefaultAsync(t => t.Id == id, ct)
                     ?? throw new KeyNotFoundException($"No existe el ticket {id}.");

        if (ticket.Estatus == EstatusTicket.Cerrado)
            throw new InvalidOperationException("Un ticket cerrado no puede volver a En Proceso.");

        ticket.Estatus = EstatusTicket.EnProceso;
        await db.SaveChangesAsync(ct);
        return ticket;
    }

    public async Task<Ticket> CerrarAsync(int id, int? calificacion, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var ticket = await Completa(db).FirstOrDefaultAsync(t => t.Id == id, ct)
                     ?? throw new KeyNotFoundException($"No existe el ticket {id}.");

        ticket.Cerrar(DateTime.Now, calificacion); // regla de dominio en Core
        await db.SaveChangesAsync(ct);
        return ticket; // ya incluye Prioridad: el llamador puede leer CumpleSla
    }

    private static bool TryRangoMes(string? mes, out DateTime desde, out DateTime hasta)
    {
        desde = hasta = default;
        if (string.IsNullOrWhiteSpace(mes)) return false;
        if (!DateTime.TryParseExact(mes, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out desde))
            return false;

        hasta = desde.AddMonths(1);
        return true;
    }

    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}