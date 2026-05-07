        using Microsoft.EntityFrameworkCore;
using MangoWorld.Models;

namespace MangoWorld.Data
{
    public class MangoWorldContext : DbContext
    {
        public MangoWorldContext(DbContextOptions<MangoWorldContext> options) : base(options) { }

        public DbSet<Departamento>   Departamentos   { get; set; }
        public DbSet<Rol>            Roles           { get; set; }
        public DbSet<EstadoPedido>   EstadosPedido   { get; set; }
        public DbSet<Usuario>        Usuarios        { get; set; }
        public DbSet<Variedad>       Variedades      { get; set; }
        public DbSet<PrecioVariedad> PreciosVariedad { get; set; }
        public DbSet<Stock>          Stock           { get; set; }
        public DbSet<Pedido>         Pedidos         { get; set; }
        public DbSet<DetallePedido>  DetallesPedido  { get; set; }
        public DbSet<HistorialEstado> HistorialEstados { get; set; }
        public DbSet<Comentario>     Comentarios     { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Departamento>(e => {
                e.ToTable("Departamento");
                e.HasKey(d => d.DepartamentoID);
            });

            modelBuilder.Entity<Rol>(e => {
                e.ToTable("Rol");
                e.HasKey(r => r.RolID);
                e.HasIndex(r => r.Nombre).IsUnique().HasDatabaseName("UQ_Rol_Nombre");
            });

            modelBuilder.Entity<EstadoPedido>(e => {
                e.ToTable("EstadoPedido");
                e.HasKey(ep => ep.EstadoID);
                e.HasIndex(ep => ep.Nombre).IsUnique().HasDatabaseName("UQ_Estado_Nombre");
            });

            modelBuilder.Entity<Usuario>(e => {
                e.ToTable("Usuario");
                e.HasKey(u => u.UsuarioID);
                e.HasIndex(u => u.Correo).IsUnique().HasDatabaseName("UQ_Usuario_Correo");
                e.HasOne(u => u.Rol)
                 .WithMany(r => r.Usuarios)
                 .HasForeignKey(u => u.RolID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Variedad>(e => {
                e.ToTable("Variedad");
                e.HasKey(v => v.VariedadID);
                e.HasIndex(v => v.Nombre).IsUnique().HasDatabaseName("UQ_Variedad_Nombre");
                e.Ignore(v => v.PrecioVigente);
                e.Ignore(v => v.StockDisponible);
                e.Ignore(v => v.Disponible);
            });

            modelBuilder.Entity<PrecioVariedad>(e => {
                e.ToTable("PrecioVariedad");
                e.HasKey(p => p.PrecioID);
                // La columna en BD se llama PrecioXBolsa (renombrada con sp_rename)
                e.Property(p => p.PrecioXBolsa).HasColumnName("PrecioXBolsa");
                e.HasOne(p => p.Variedad)
                 .WithMany(v => v.Precios)
                 .HasForeignKey(p => p.VariedadID)
                 .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(p => p.UsuarioCreador)
                 .WithMany()
                 .HasForeignKey(p => p.CreadoPor)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Stock>(e => {
                e.ToTable("Stock");
                e.HasKey(s => s.StockID);
                e.HasIndex(s => s.VariedadID).IsUnique().HasDatabaseName("UQ_Stock_Variedad");
                // La columna en BD se llama CantidadDisponibleLb (la mapeamos al nuevo nombre C#)
                e.Property(s => s.CantidadDisponible).HasColumnName("CantidadDisponibleLb");
                e.HasOne(s => s.Variedad)
                 .WithOne(v => v.Stock)
                 .HasForeignKey<Stock>(s => s.VariedadID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Pedido>(e => {
                e.ToTable("Pedido");
                e.HasKey(p => p.PedidoID);
                e.Ignore(p => p.TotalCalculado);
                e.HasOne(p => p.Usuario).WithMany(u => u.Pedidos).HasForeignKey(p => p.UsuarioID).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(p => p.Estado).WithMany(ep => ep.Pedidos).HasForeignKey(p => p.EstadoID).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(p => p.Departamento).WithMany(d => d.Pedidos).HasForeignKey(p => p.DepartamentoID).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<DetallePedido>(e => {


                e.ToTable("DetallePedido");
                e.HasKey(d => d.DetalleID);
                e.ToTable(tb => tb.HasTrigger("trg_ActualizarTotalPedido")); // agregar esta línea
                e.Ignore(d => d.Subtotal);

                e.ToTable("DetallePedido");
                e.HasKey(d => d.DetalleID);
                e.Ignore(d => d.Subtotal);
                e.HasOne(d => d.Pedido).WithMany(p => p.Detalles).HasForeignKey(d => d.PedidoID).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(d => d.Variedad).WithMany(v => v.Detalles).HasForeignKey(d => d.VariedadID).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<HistorialEstado>(e => {
                e.ToTable("HistorialEstado");
                e.HasKey(h => h.HistorialID);
                e.HasOne(h => h.Pedido).WithMany(p => p.Historiales).HasForeignKey(h => h.PedidoID).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(h => h.Estado).WithMany(ep => ep.Historiales).HasForeignKey(h => h.EstadoID).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(h => h.UsuarioQueCambio).WithMany(u => u.HistorialesGenerados).HasForeignKey(h => h.CambiadoPor).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Comentario>(e => {
                e.ToTable("Comentario");
                e.HasKey(c => c.ComentarioID);
                e.HasOne(c => c.Variedad).WithMany(v => v.Comentarios).HasForeignKey(c => c.VariedadID).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(c => c.Usuario).WithMany(u => u.Comentarios).HasForeignKey(c => c.UsuarioID).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(c => c.Pedido).WithMany(p => p.Comentarios).HasForeignKey(c => c.PedidoID).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(c => c.UsuarioAprobador).WithMany().HasForeignKey(c => c.AprobadoPor).OnDelete(DeleteBehavior.SetNull);
            });
        }
    }
}
