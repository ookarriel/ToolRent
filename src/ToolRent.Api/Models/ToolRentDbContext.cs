using Microsoft.EntityFrameworkCore;

namespace ToolRent.Api.Models;

/// <summary>
/// DbContext de ToolRent. Un DbContext por petición HTTP (AddScoped, implícito
/// en AddDbContext). Mapea las entidades al modelo relacional de SQL Server.
/// </summary>
public partial class ToolRentDbContext : DbContext
{
    public ToolRentDbContext() { }

    public ToolRentDbContext(DbContextOptions<ToolRentDbContext> options) : base(options) { }

    public virtual DbSet<Categoria> Categorias { get; set; }
    public virtual DbSet<Herramienta> Herramientas { get; set; }
    public virtual DbSet<Cliente> Clientes { get; set; }
    public virtual DbSet<Arriendo> Arriendos { get; set; }
    public virtual DbSet<Mantencion> Mantenciones { get; set; }
    public virtual DbSet<Rol> Roles { get; set; }
    public virtual DbSet<Usuario> Usuarios { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---- Categoria ----
        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.HasKey(e => e.IdCategoria);
            entity.Property(e => e.IdCategoria).HasColumnName("id_categoria");
            entity.Property(e => e.Nombre).HasMaxLength(50).HasColumnName("nombre");

            // Datos base del dominio (migración los inserta)
            entity.HasData(
                new Categoria { IdCategoria = 1, Nombre = "Herramienta Eléctrica" },
                new Categoria { IdCategoria = 2, Nombre = "Herramienta Manual" },
                new Categoria { IdCategoria = 3, Nombre = "Maquinaria Pesada" },
                new Categoria { IdCategoria = 4, Nombre = "Equipo de Medición" }
            );
        });

        // ---- Herramienta (entidad principal) ----
        modelBuilder.Entity<Herramienta>(entity =>
        {
            entity.HasKey(e => e.IdHerramienta);
            entity.Property(e => e.IdHerramienta).HasColumnName("id_herramienta");
            entity.Property(e => e.CodigoPatrimonial).HasMaxLength(20).HasColumnName("codigo_patrimonial");
            entity.Property(e => e.Nombre).HasMaxLength(100).HasColumnName("nombre");
            entity.Property(e => e.Marca).HasMaxLength(60).HasColumnName("marca");
            entity.Property(e => e.TarifaDiaria).HasColumnType("decimal(10,2)").HasColumnName("tarifa_diaria");
            entity.Property(e => e.Estado).HasMaxLength(20).HasColumnName("estado");
            entity.Property(e => e.IdCategoria).HasColumnName("id_categoria");

            // Código patrimonial único: lo impone la BD, además de la validación del controlador
            entity.HasIndex(e => e.CodigoPatrimonial).IsUnique();

            entity.HasOne(e => e.IdCategoriaNavigation)
                  .WithMany(c => c.Herramientas)
                  .HasForeignKey(e => e.IdCategoria)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Cliente ----
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.IdCliente);
            entity.Property(e => e.IdCliente).HasColumnName("id_cliente");
            entity.Property(e => e.Nombre).HasMaxLength(100).HasColumnName("nombre");
            entity.Property(e => e.Email).HasMaxLength(100).HasColumnName("email");
            entity.Property(e => e.Telefono).HasMaxLength(20).HasColumnName("telefono");

            entity.HasIndex(e => e.Email).IsUnique();
        });

        // ---- Arriendo ----
        modelBuilder.Entity<Arriendo>(entity =>
        {
            entity.HasKey(e => e.IdArriendo);
            entity.Property(e => e.IdArriendo).HasColumnName("id_arriendo");
            entity.Property(e => e.IdHerramienta).HasColumnName("id_herramienta");
            entity.Property(e => e.IdCliente).HasColumnName("id_cliente");
            entity.Property(e => e.FechaInicio).HasColumnName("fecha_inicio");
            entity.Property(e => e.FechaFin).HasColumnName("fecha_fin");
            entity.Property(e => e.Estado).HasMaxLength(20).HasColumnName("estado");
            entity.Property(e => e.MontoTotal).HasColumnType("decimal(12,2)").HasColumnName("monto_total");

            entity.HasOne(e => e.IdHerramientaNavigation)
                  .WithMany(h => h.Arriendos)
                  .HasForeignKey(e => e.IdHerramienta)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.IdClienteNavigation)
                  .WithMany(c => c.Arriendos)
                  .HasForeignKey(e => e.IdCliente)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Mantencion ----
        modelBuilder.Entity<Mantencion>(entity =>
        {
            entity.HasKey(e => e.IdMantencion);
            entity.Property(e => e.IdMantencion).HasColumnName("id_mantencion");
            entity.Property(e => e.IdHerramienta).HasColumnName("id_herramienta");
            entity.Property(e => e.FechaInicio).HasColumnName("fecha_inicio");
            entity.Property(e => e.FechaFin).HasColumnName("fecha_fin");
            entity.Property(e => e.Descripcion).HasMaxLength(200).HasColumnName("descripcion");
            entity.Property(e => e.Costo).HasColumnType("decimal(12,2)").HasColumnName("costo");

            entity.HasOne(e => e.IdHerramientaNavigation)
                  .WithMany(h => h.Mantenciones)
                  .HasForeignKey(e => e.IdHerramienta)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ---- Rol ----
        modelBuilder.Entity<Rol>(entity =>
        {
            entity.HasKey(e => e.IdRol);
            entity.Property(e => e.IdRol).HasColumnName("id_rol");
            entity.Property(e => e.Nombre).HasMaxLength(30).HasColumnName("nombre");

            entity.HasData(
                new Rol { IdRol = 1, Nombre = "Administrador" },
                new Rol { IdRol = 2, Nombre = "Cliente" }
            );
        });

        // ---- Usuario ----
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario);
            entity.Property(e => e.IdUsuario).HasColumnName("id_usuario");
            entity.Property(e => e.Nombre).HasMaxLength(100).HasColumnName("nombre");
            entity.Property(e => e.Email).HasMaxLength(100).HasColumnName("email");
            entity.Property(e => e.PasswordHash).HasMaxLength(100).HasColumnName("password_hash");
            entity.Property(e => e.IdRol).HasColumnName("id_rol");

            entity.HasIndex(e => e.Email).IsUnique();

            entity.HasOne(e => e.IdRolNavigation)
                  .WithMany(r => r.Usuarios)
                  .HasForeignKey(e => e.IdRol)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
