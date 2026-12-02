namespace ControlTickets.Core.Abstractions;

public sealed record ResultadoImportacion(int Importados, int Duplicados, IReadOnlyList<string> Errores);

public interface IImportadorCsv
{
    Task<ResultadoImportacion> ImportarAsync(Stream csv, CancellationToken ct = default);
}