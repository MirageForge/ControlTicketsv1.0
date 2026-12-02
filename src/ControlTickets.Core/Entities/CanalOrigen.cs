namespace ControlTickets.Core.Entities;

public class CanalOrigen
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>true = canal formal (Portal de Tickets). false = demanda informal.</summary>
    public bool EsFormal { get; set; }

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}