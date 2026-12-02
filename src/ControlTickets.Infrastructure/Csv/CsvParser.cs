using System.Text;

namespace ControlTickets.Infrastructure.Csv;

internal static class CsvParser
{
    /// <summary>Detecta coma o punto y coma según la cabecera (Excel regional usa ambos).</summary>
    public static char DetectarDelimitador(string contenido)
    {
        var fin = contenido.IndexOfAny(['\r', '\n']);
        var cabecera = fin < 0 ? contenido : contenido[..fin];
        return cabecera.Count(c => c == ';') > cabecera.Count(c => c == ',') ? ';' : ',';
    }

    /// <summary>Parser RFC 4180: comillas, comillas escapadas ("") y saltos de línea dentro de campos.</summary>
    public static List<string[]> Parsear(string contenido, char delimitador)
    {
        var filas = new List<string[]>();
        var fila = new List<string>();
        var campo = new StringBuilder();
        var entreComillas = false;

        for (var i = 0; i < contenido.Length; i++)
        {
            var c = contenido[i];

            if (entreComillas)
            {
                if (c == '"')
                {
                    if (i + 1 < contenido.Length && contenido[i + 1] == '"') { campo.Append('"'); i++; }
                    else entreComillas = false;
                }
                else campo.Append(c);
            }
            else if (c == '"') entreComillas = true;
            else if (c == delimitador) { fila.Add(campo.ToString()); campo.Clear(); }
            else if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < contenido.Length && contenido[i + 1] == '\n') i++;
                fila.Add(campo.ToString());
                campo.Clear();
                AgregarFila(filas, fila);
                fila = new List<string>();
            }
            else campo.Append(c);
        }

        if (campo.Length > 0 || fila.Count > 0)
        {
            fila.Add(campo.ToString());
            AgregarFila(filas, fila);
        }

        return filas;
    }

    private static void AgregarFila(List<string[]> filas, List<string> fila)
    {
        if (fila.Count == 1 && string.IsNullOrWhiteSpace(fila[0])) return; // línea vacía
        filas.Add(fila.ToArray());
    }
}