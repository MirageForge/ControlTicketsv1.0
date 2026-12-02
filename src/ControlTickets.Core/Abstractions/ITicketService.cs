using ControlTickets.Core.Entities;
using ControlTickets.Core.Enums;

namespace ControlTickets.Core.Abstractions;

/// <param name="Mes">Formato yyyy-MM, o null para todos los meses.</param>
public sealed record FiltroTickets(
    string? Mes = null,
    string? Texto = null,
    EstatusTicket? Estatus = null,
    bool SoloImpactoCliente = false);

public interface ITicketService
{
    Task<List<Ticket>> ObtenerAsync(FiltroTickets filtro, CancellationToken ct = default);
    Task<Ticket?> ObtenerPorIdAsync(int id, CancellationToken ct = default);
    Task<List<string>> ObtenerMesesAsync(CancellationToken ct = default);
    Task<Ticket> CrearAsync(Ticket ticket, CancellationToken ct = default);
    Task<Ticket> MarcarEnProcesoAsync(int id, CancellationToken ct = default);
    Task<Ticket> CerrarAsync(int id, int? calificacion, CancellationToken ct = default);
}