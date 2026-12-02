using System.Globalization;
using ControlTickets.Core.Entities;
using ControlTickets.Core.Enums;

namespace ControlTickets.UI.Services;

/// <summary>Helpers de presentación (clases CSS y formato) compartidos por las páginas.</summary>
public static class Presentacion
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Ancho CSS válido ("85.5%") sin importar la cultura del servidor.</summary>
    public static string Ancho(double porcentaje) =>
        Math.Clamp(porcentaje, 0, 100).ToString("0.##", Inv) + "%";

    public static string ClasePrioridad(Prioridad p) => p.Orden switch
    {
        1 => "text-bg-danger",
        2 => "text-bg-warning",
        3 => "text-bg-info",
        _ => "text-bg-secondary"
    };

    public static string ClaseEstatus(EstatusTicket e) => e switch
    {
        EstatusTicket.Cerrado => "text-bg-success",
        EstatusTicket.EnProceso => "text-bg-warning",
        _ => "text-bg-primary"
    };

    public static string TextoEstatus(EstatusTicket e) => e switch
    {
        EstatusTicket.Cerrado => "Cerrado",
        EstatusTicket.EnProceso => "En proceso",
        _ => "Abierto"
    };

    public static (string Clase, string Texto) EstadoSla(Ticket t)
    {
        if (t.Estatus == EstatusTicket.Cerrado)
            return t.CumpleSla
                ? ("bg-success-subtle text-success-emphasis", "En tiempo")
                : ("bg-danger-subtle text-danger-emphasis", "Fuera de SLA");

        return t.CumpleSla
            ? ("bg-secondary-subtle text-secondary-emphasis", "En curso")
            : ("bg-danger-subtle text-danger-emphasis", "SLA vencido");
    }
}