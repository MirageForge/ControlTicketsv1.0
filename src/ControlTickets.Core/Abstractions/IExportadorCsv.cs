using ControlTickets.Core.Entities;

namespace ControlTickets.Core.Abstractions;

public interface IExportadorCsv
{
    /// <summary>Devuelve el CSV en UTF-8 con BOM (Excel muestra bien los acentos).</summary>
    byte[] Exportar(IEnumerable<Ticket> tickets);
}