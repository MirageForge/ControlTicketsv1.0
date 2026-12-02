using ControlTickets.Core.Entities;
using ControlTickets.Core.Enums;

namespace ControlTickets.Core.Reporting;

public sealed record ResumenEjecutivo(
    int TotalTickets,
    int Abiertos,
    int Cerrados,
    double PorcentajeCumplimientoSla,
    double PorcentajeCanalFormal,
    double PorcentajeCanalInformal,
    double? IndiceCalidad,
    double HorasProtegidas,
    int TicketsConImpactoCliente);

public static class CalculadorIndicadores
{
    /// <summary>
    /// Calcula los KPI del dashboard. Los tickets deben venir con Prioridad y CanalOrigen cargados.
    /// El % de SLA se calcula solo sobre tickets cerrados.
    /// </summary>
    public static ResumenEjecutivo Calcular(IEnumerable<Ticket> tickets)
    {
        var lista = tickets as IReadOnlyCollection<Ticket> ?? tickets.ToList();
        var cerrados = lista.Where(t => t.Estatus == EstatusTicket.Cerrado).ToList();

        var pctSla = cerrados.Count == 0 ? 0 : 100.0 * cerrados.Count(t => t.CumpleSla) / cerrados.Count;
        var pctFormal = lista.Count == 0 ? 0 : 100.0 * lista.Count(t => t.CanalOrigen.EsFormal) / lista.Count;

        var calificados = lista.Where(t => t.CalificacionCalidad.HasValue).ToList();
        double? calidad = calificados.Count == 0
            ? null
            : Math.Round(calificados.Average(t => t.CalificacionCalidad!.Value), 2);

        return new ResumenEjecutivo(
            TotalTickets: lista.Count,
            Abiertos: lista.Count - cerrados.Count,
            Cerrados: cerrados.Count,
            PorcentajeCumplimientoSla: Math.Round(pctSla, 1),
            PorcentajeCanalFormal: Math.Round(pctFormal, 1),
            PorcentajeCanalInformal: lista.Count == 0 ? 0 : Math.Round(100 - pctFormal, 1),
            IndiceCalidad: calidad,
            HorasProtegidas: Math.Round(lista.Sum(t => t.HorasProductivasProtegidas), 1),
            TicketsConImpactoCliente: lista.Count(t => t.ImpactaClienteExterno));
    }
}