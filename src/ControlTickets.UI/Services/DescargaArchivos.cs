using Microsoft.JSInterop;

namespace ControlTickets.UI.Services;

/// <summary>Descarga archivos en el navegador (web) o en el WebView (WPF).</summary>
public sealed class DescargaArchivos(IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _modulo;

    public async Task DescargarAsync(string nombre, string contentType, byte[] contenido)
    {
        _modulo ??= await js.InvokeAsync<IJSObjectReference>(
            "import", "./_content/ControlTickets.UI/js/descargas.js");

        using var stream = new MemoryStream(contenido);
        using var referencia = new DotNetStreamReference(stream);
        await _modulo.InvokeVoidAsync("descargarArchivo", nombre, contentType, referencia);
    }

    public async ValueTask DisposeAsync()
    {
        if (_modulo is null) return;
        try { await _modulo.DisposeAsync(); }
        catch (JSDisconnectedException) { /* el circuito ya se cerró */ }
    }
}