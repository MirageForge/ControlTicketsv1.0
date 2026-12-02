using ControlTickets.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ControlTickets.Infrastructure.Data;

public class TicketsDbContext(DbContextOptions<TicketsDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Prioridad> Prioridades => Set<Prioridad>();
    public DbSet<CanalOrigen> Canales => Set<CanalOrigen>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Categoria>(e =>
        {
            e.Property(x => x.Nombre).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        mb.Entity<Prioridad>(e =>
        {
            e.Property(x => x.Nombre).IsRequired().HasMaxLength(50);
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        mb.Entity<CanalOrigen>(e =>
        {
            e.Property(x => x.Nombre).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        mb.Entity<Ticket>(e =>
        {
            e.Property(t => t.CodigoTicket).IsRequired().HasMaxLength(30);
            e.Property(t => t.Solicitante).IsRequired().HasMaxLength(150);
            e.Property(t => t.Asunto).IsRequired().HasMaxLength(500);
            e.Property(t => t.Estatus).HasConversion<string>().HasMaxLength(20);

            // CodigoTicket NO es único: "SIN-TICKET" se repite y el historial real trae IDs duplicados.
            e.HasIndex(t => t.CodigoTicket);
            e.HasIndex(t => t.FechaApertura);
            e.HasIndex(t => t.Estatus);

            e.HasOne(t => t.Categoria).WithMany(c => c.Tickets)
                .HasForeignKey(t => t.CategoriaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.Prioridad).WithMany(p => p.Tickets)
                .HasForeignKey(t => t.PrioridadId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.CanalOrigen).WithMany(c => c.Tickets)
                .HasForeignKey(t => t.CanalOrigenId).OnDelete(DeleteBehavior.Restrict);

            e.ToTable(t => t.HasCheckConstraint(
                "CK_Ticket_Calificacion",
                "CalificacionCalidad IS NULL OR (CalificacionCalidad BETWEEN 1 AND 5)"));

            // Propiedades calculadas: no se persisten.
            e.Ignore(t => t.MesReporte);
            e.Ignore(t => t.TiempoResolucionDias);
            e.Ignore(t => t.CumpleSla);
            e.Ignore(t => t.HorasProductivasProtegidas);
        });
    }
}