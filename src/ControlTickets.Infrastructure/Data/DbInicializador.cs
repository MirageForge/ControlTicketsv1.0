using ControlTickets.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ControlTickets.Infrastructure.Data;

public static class DbInicializador
{
    /// <summary>Crea la BD si no existe y siembra los catálogos (idempotente).</summary>
    public static async Task InicializarAsync(
        IDbContextFactory<TicketsDbContext> factory, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.EnsureCreatedAsync(ct);

        if (!await db.Categorias.AnyAsync(ct))
        {
            db.Categorias.AddRange(
                new Categoria { Nombre = "Accesos y Permisos" },
                new Categoria { Nombre = "Hardware y Equipos" },
                new Categoria { Nombre = "Software y Redes" },
                new Categoria { Nombre = "Virtualización / Infraestructura" },
                new Categoria { Nombre = "Soporte General" });
        }

        if (!await db.Prioridades.AnyAsync(ct))
        {
            // HorasEstimadasProtegidas son SUPUESTOS iniciales: calíbralos con tu operación real.
            db.Prioridades.AddRange(
                new Prioridad { Nombre = "Crítica", SlaObjetivoDias = 0.5, HorasEstimadasProtegidas = 4.0, Orden = 1 },
                new Prioridad { Nombre = "Alta", SlaObjetivoDias = 1.0, HorasEstimadasProtegidas = 2.0, Orden = 2 },
                new Prioridad { Nombre = "Media", SlaObjetivoDias = 2.0, HorasEstimadasProtegidas = 1.0, Orden = 3 },
                new Prioridad { Nombre = "Baja", SlaObjetivoDias = 5.0, HorasEstimadasProtegidas = 0.5, Orden = 4 });
        }

        if (!await db.Canales.AnyAsync(ct))
        {
            db.Canales.AddRange(
                new CanalOrigen { Nombre = "Portal de Tickets", EsFormal = true },
                new CanalOrigen { Nombre = "Correo Directo", EsFormal = false },
                new CanalOrigen { Nombre = "Chat / Teams", EsFormal = false },
                new CanalOrigen { Nombre = "Presencial / Pasillo", EsFormal = false },
                new CanalOrigen { Nombre = "Llamada Telefónica", EsFormal = false });
        }

        await db.SaveChangesAsync(ct);
    }
}