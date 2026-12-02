namespace ControlTickets.Core.Entities;

public class Prioridad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>SLA objetivo en días (ej. 0.5 = medio día).</summary>
    public double SlaObjetivoDias { get; set; }

    /// <summary>
    /// Horas productivas que se estima se pierden si el incidente se atiende de forma
    /// informal o tardía. Es un SUPUESTO configurable, no una medición.
    /// </summary>
    public double HorasEstimadasProtegidas { get; set; }

    public int Orden { get; set; }
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}