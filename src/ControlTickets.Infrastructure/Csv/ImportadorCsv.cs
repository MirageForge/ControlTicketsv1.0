using System.Globalization;
using System.Text;
using ControlTickets.Core.Abstractions;
using ControlTickets.Core.Entities;
using ControlTickets.Core.Enums;
using ControlTickets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ControlTickets.Infrastructure.Csv;

public class ImportadorCsv(IDbContextFactory<TicketsDbContext> factory) : IImportadorCsv
{
    private static readonly string[] FormatosFecha =
    [
        "yyyy-MM-dd", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss",
        "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm", "dd/MM/yyyy HH:mm:ss"
    ];

    private static readonly string[] Obligatorias =
        ["fecha_apertura", "solicitante", "asunto", "categoria", "prioridad", "canal_origen"];

    public async Task<ResultadoImportacion> ImportarAsync(Stream csv, CancellationToken ct = default)
    {
        // Lectura 100% asíncrona a memoria: evita lecturas síncronas sobre el stream de InputFile.
        using var ms = new MemoryStream();
        await csv.CopyToAsync(ms, ct);

        var contenido = Decodificar(ms.ToArray());
        var filas = CsvParser.Parsear(contenido, CsvParser.DetectarDelimitador(contenido));

        if (filas.Count < 2)
            return new ResultadoImportacion(0, 0, ["El archivo no contiene datos."]);

        var indice = new Dictionary<string, int>();
        for (var i = 0; i < filas[0].Length; i++)
            indice.TryAdd(TextoUtil.Normalizar(filas[0][i]), i);

        var faltantes = Obligatorias.Where(c => !indice.ContainsKey(c)).ToList();
        if (faltantes.Count > 0)
            return new ResultadoImportacion(0, 0, [$"Faltan columnas obligatorias: {string.Join(", ", faltantes)}."]);

        await using var db = await factory.CreateDbContextAsync(ct);

        var categorias = (await db.Categorias.AsNoTracking().ToListAsync(ct))
            .ToDictionary(c => TextoUtil.Normalizar(c.Nombre));
        var prioridades = (await db.Prioridades.AsNoTracking().ToListAsync(ct))
            .ToDictionary(p => TextoUtil.Normalizar(p.Nombre));
        var canales = (await db.Canales.AsNoTracking().ToListAsync(ct))
            .ToDictionary(c => TextoUtil.Normalizar(c.Nombre));

        // Conteo de tickets ya existentes por llave, para que re-importar el mismo archivo no duplique.
        // Se cuenta (no se usa un set) porque el historial real tiene eventos idénticos el mismo día.
        var existentes = await db.Tickets.AsNoTracking()
            .Select(t => new { t.CodigoTicket, t.FechaApertura, t.Solicitante, t.Asunto })
            .ToListAsync(ct);

        var enBd = new Dictionary<string, int>();
        foreach (var t in existentes)
        {
            var k = Llave(t.CodigoTicket, t.FechaApertura, t.Solicitante, t.Asunto);
            enBd[k] = enBd.GetValueOrDefault(k) + 1;
        }

        var enArchivo = new Dictionary<string, int>();
        var nuevos = new List<Ticket>();
        var errores = new List<string>();
        var duplicados = 0;

        for (var n = 1; n < filas.Count; n++)
        {
            var fila = filas[n];
            var numero = n + 1; // número de fila tal como se ve en Excel

            string Celda(string columna) =>
                indice.TryGetValue(columna, out var k) && k < fila.Length ? fila[k].Trim() : string.Empty;

            if (!TryFecha(Celda("fecha_apertura"), out var apertura))
            { errores.Add($"Fila {numero}: Fecha_Apertura inválida ('{Celda("fecha_apertura")}')."); continue; }

            var solicitante = Celda("solicitante");
            var asunto = Celda("asunto");
            if (solicitante.Length == 0 || asunto.Length == 0)
            { errores.Add($"Fila {numero}: Solicitante y Asunto son obligatorios."); continue; }

            if (!categorias.TryGetValue(TextoUtil.Normalizar(Celda("categoria")), out var categoria))
            { errores.Add($"Fila {numero}: categoría desconocida ('{Celda("categoria")}')."); continue; }

            if (!prioridades.TryGetValue(TextoUtil.Normalizar(Celda("prioridad")), out var prioridad))
            { errores.Add($"Fila {numero}: prioridad desconocida ('{Celda("prioridad")}')."); continue; }

            if (!canales.TryGetValue(TextoUtil.Normalizar(Celda("canal_origen")), out var canal))
            { errores.Add($"Fila {numero}: canal desconocido ('{Celda("canal_origen")}')."); continue; }

            DateTime? cierre = null;
            var textoCierre = Celda("fecha_cierre");
            if (textoCierre.Length > 0)
            {
                if (!TryFecha(textoCierre, out var c))
                { errores.Add($"Fila {numero}: Fecha_Cierre inválida ('{textoCierre}')."); continue; }
                cierre = c;
            }

            if (!TryEstatus(Celda("estatus"), cierre.HasValue, out var estatus))
            { errores.Add($"Fila {numero}: estatus desconocido ('{Celda("estatus")}')."); continue; }

            if (estatus == EstatusTicket.Cerrado && cierre is null)
            { errores.Add($"Fila {numero}: ticket cerrado sin Fecha_Cierre."); continue; }

            if (estatus != EstatusTicket.Cerrado && cierre is not null)
            { errores.Add($"Fila {numero}: tiene Fecha_Cierre pero el estatus no es Cerrado."); continue; }

            if (cierre < apertura)
            { errores.Add($"Fila {numero}: Fecha_Cierre anterior a Fecha_Apertura."); continue; }

            int? calificacion = null;
            var textoCal = Celda("calificacion_calidad");
            if (textoCal.Length > 0)
            {
                if (!int.TryParse(textoCal, out var cal) || cal is < 1 or > 5)
                { errores.Add($"Fila {numero}: Calificacion_Calidad debe ser 1-5 ('{textoCal}')."); continue; }
                calificacion = cal;
            }

            var codigo = Celda("id_ticket");
            if (codigo.Length == 0) codigo = Ticket.SinTicket;
            codigo = codigo.ToUpperInvariant();

            // Duplicados contra lo que ya está en la BD.
            var llave = Llave(codigo, apertura, solicitante, asunto);
            enArchivo[llave] = enArchivo.GetValueOrDefault(llave) + 1;
            if (enArchivo[llave] <= enBd.GetValueOrDefault(llave))
            { duplicados++; continue; }

            nuevos.Add(new Ticket
            {
                CodigoTicket = codigo,
                FechaApertura = apertura,
                FechaCierre = cierre,
                Solicitante = solicitante,
                Asunto = asunto,
                Estatus = estatus,
                ImpactaClienteExterno = EsVerdadero(Celda("impacta_cliente")),
                CalificacionCalidad = calificacion,
                CategoriaId = categoria.Id,
                PrioridadId = prioridad.Id,
                CanalOrigenId = canal.Id
            });
        }

        if (nuevos.Count > 0)
        {
            db.Tickets.AddRange(nuevos);
            await db.SaveChangesAsync(ct);
        }

        return new ResultadoImportacion(nuevos.Count, duplicados, errores);
    }

    private static string Llave(string codigo, DateTime apertura, string solicitante, string asunto) =>
        $"{codigo.Trim().ToUpperInvariant()}|{apertura:yyyyMMdd}|{TextoUtil.Normalizar(solicitante)}|{TextoUtil.Normalizar(asunto)}";

    private static bool TryFecha(string texto, out DateTime fecha) =>
        DateTime.TryParseExact(texto, FormatosFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha);

    private static bool TryEstatus(string texto, bool tieneCierre, out EstatusTicket estatus)
    {
        var clave = TextoUtil.Normalizar(texto).Replace(" ", "").Replace("_", "");
        switch (clave)
        {
            case "": estatus = tieneCierre ? EstatusTicket.Cerrado : EstatusTicket.Abierto; return true;
            case "abierto": estatus = EstatusTicket.Abierto; return true;
            case "enproceso": estatus = EstatusTicket.EnProceso; return true;
            case "cerrado": estatus = EstatusTicket.Cerrado; return true;
            default: estatus = default; return false;
        }
    }

    private static bool EsVerdadero(string texto) =>
        TextoUtil.Normalizar(texto) is "si" or "true" or "1" or "x" or "yes";

    /// <summary>UTF-8 estricto; si falla (CSV guardado como ANSI desde Excel) cae a Latin-1.</summary>
    private static string Decodificar(byte[] datos)
    {
        var inicio = datos.Length >= 3 && datos[0] == 0xEF && datos[1] == 0xBB && datos[2] == 0xBF ? 3 : 0;
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(datos, inicio, datos.Length - inicio);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(datos, inicio, datos.Length - inicio);
        }
    }
}