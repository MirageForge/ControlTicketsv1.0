using ControlTickets.Core.Entities;

namespace ControlTickets.Core.Abstractions;

public interface ICatalogoService
{
    Task<List<Categoria>> ObtenerCategoriasAsync(CancellationToken ct = default);
    Task<List<Prioridad>> ObtenerPrioridadesAsync(CancellationToken ct = default);
    Task<List<CanalOrigen>> ObtenerCanalesAsync(CancellationToken ct = default);
}