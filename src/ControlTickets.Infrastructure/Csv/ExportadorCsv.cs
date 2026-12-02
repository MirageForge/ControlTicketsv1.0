using System.Globalization;
using System.Text;
using ControlTickets.Core.Abstractions;
using ControlTickets.Core.Entities;
using ControlTickets.Core.Enums;

namespace ControlTickets.Infrastructure.Csv;

public class ExportadorCsv : IExportadorCsv
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly char[] Especiales = [',', '"', '\r', '\n'];

    private static readonly string[] Cabecera =
    [
        "Fecha_Apertura", "Mes_Reporte", "ID_Ticket", "Canal_Origen", "Solicitante", "Categoria",
        "Asunto", "Prioridad", "Estatus", "Fecha_Cierre", "Tiempo_Resolucion_Dias",
        "Cumplimiento_SLA", "Impacta_Cliente", "Calificacion_Calidad"
    ];

    public byte[] Exportar(IEnumerable<Ticket> tickets)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", Cabecera));

        foreach (var t in tickets)
        {
            string[] campos =
            [
                Fecha(t.FechaApertura),
                t.MesReporte,
                t.CodigoTicket,
                t.CanalOrigen.Nombre,
                t.Solicitante,
                t.Categoria.Nombre,
                t.Asunto,
                t.Prioridad.Nombre,
                t.Estatus switch
                {
                    EstatusTicket.EnProceso => "En Proceso",
                    EstatusTicket.Cerrado => "Cerrado",
                    _ => "Abierto"
                },
                t.FechaCierre is { } c ? Fecha(c) : "",
                t.TiempoResolucionDias.ToString("0.##", Inv),
                t.CumpleSla ? "En Tiempo" : "Fuera de SLA",
                t.ImpactaClienteExterno ? "Sí" : "No",
                t.CalificacionCalidad?.ToString(Inv) ?? ""
            ];

            sb.AppendLine(string.Join(",", campos.Select(Escapar)));
        }

        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        return [.. utf8.GetPreamble(), .. utf8.GetBytes(sb.ToString())];
    }

    private static string Fecha(DateTime f) =>
        f.TimeOfDay == TimeSpan.Zero ? f.ToString("yyyy-MM-dd", Inv) : f.ToString("yyyy-MM-dd HH:mm", Inv);

    private static string Escapar(string valor)
    {
        // Evita inyección de fórmulas al abrir en Excel.
        if (valor.Length > 0 && (valor[0] is '=' or '+' or '-' or '@'))
            valor = "'" + valor;

        return valor.IndexOfAny(Especiales) >= 0
            ? $"\"{valor.Replace("\"", "\"\"")}\""
            : valor;
    }
}