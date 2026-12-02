using System.Globalization;
using ControlTickets.Core.Enums;
using ControlTickets.Core.Rules;

namespace ControlTickets.Core.Entities;

public class Ticket
{
    public const string SinTicket = "SIN-TICKET";

    public int Id { get; set; }
    public string CodigoTicket { get; set; } = SinTicket;
    public DateTime FechaApertura { get; set; }
    public DateTime? FechaCierre { get; set; }
    public string Solicitante { get; set; } = string.Empty;
    public string Asunto { get; set; } = string.Empty;
    public EstatusTicket Estatus { get; set; } = EstatusTicket.Abierto;

    // Calidad y negocio
    public bool ImpactaClienteExterno { get; set; }
    public int? CalificacionCalidad { get; set; }

    // Relaciones
    public int CategoriaId { get; set; }
    public Categoria Categoria { get; set; } = null!;

    public int PrioridadId { get; set; }
    public Prioridad Prioridad { get; set; } = null!;

    public int CanalOrigenId { get; set; }
    public CanalOrigen CanalOrigen { get; set; } = null!;

    // ---- Propiedades calculadas (requieren Prioridad/CanalOrigen cargados con Include) ----

    /// <summary>Mes de reporte en formato yyyy-MM, para el filtro del dashboard.</summary>
    public string MesReporte => FechaApertura.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    public double TiempoResolucionDias =>
        Math.Round(Math.Max(0, ((FechaCierre ?? DateTime.Now) - FechaApertura).TotalDays), 2);

    public bool CumpleSla => TiempoResolucionDias <= Prioridad.SlaObjetivoDias;

    /// <summary>Estimación de ahorro de horas productivas. Solo cuenta tickets cerrados.</summary>
    public double HorasProductivasProtegidas
    {
        get
        {
            if (Estatus != EstatusTicket.Cerrado) return 0;

            var horas = Prioridad.HorasEstimadasProtegidas;
            if (!CumpleSla) horas *= ReglasNegocio.FactorFueraDeSla;
            if (ImpactaClienteExterno) horas *= ReglasNegocio.FactorImpactoCliente;
            return Math.Round(horas, 2);
        }
    }

    // ---- Comportamiento de dominio ----

    /// <summary>Cierra el ticket registrando fecha exacta y, opcionalmente, la calificación (1-5).</summary>
    public void Cerrar(DateTime fechaCierre, int? calificacion = null)
    {
        if (Estatus == EstatusTicket.Cerrado)
            throw new InvalidOperationException("El ticket ya está cerrado.");

        if (fechaCierre < FechaApertura)
            throw new ArgumentException("La fecha de cierre no puede ser anterior a la de apertura.", nameof(fechaCierre));

        if (calificacion is < ReglasNegocio.CalificacionMinima or > ReglasNegocio.CalificacionMaxima)
            throw new ArgumentOutOfRangeException(nameof(calificacion),
                $"La calificación debe estar entre {ReglasNegocio.CalificacionMinima} y {ReglasNegocio.CalificacionMaxima}.");

        FechaCierre = fechaCierre;
        CalificacionCalidad = calificacion;
        Estatus = EstatusTicket.Cerrado;
    }

    /// <summary>Duplica categoría, prioridad, canal y asunto. El solicitante queda vacío.</summary>
    public Ticket Clonar() => new()
    {
        CodigoTicket = SinTicket,
        FechaApertura = DateTime.Now,
        Asunto = Asunto,
        CategoriaId = CategoriaId,
        PrioridadId = PrioridadId,
        CanalOrigenId = CanalOrigenId,
        Estatus = EstatusTicket.Abierto
    };
}