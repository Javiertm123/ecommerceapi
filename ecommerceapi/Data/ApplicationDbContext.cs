using EcommerceApp.Models; // Asegúrate que el namespace sea correcto
using Microsoft.EntityFrameworkCore;

namespace EcommerceApp.Data // Asegúrate que el namespace sea correcto
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // Define las Tablas de la Base de Datos
        public DbSet<User> Users { get; set; } = null!; // null! indica a EF Core que estas propiedades serán inicializadas
        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<Order> Orders { get; set; } = null!;
        public DbSet<OrderItem> OrderItems { get; set; } = null!;
        public DbSet<Company> Companies { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configura las relaciones y restricciones usando Fluent API

            // --- Configuración de User ---
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Email).IsUnique(); // Email debe ser único
                entity.Property(u => u.Email).HasMaxLength(255).IsRequired(); // Email requerido y con longitud máxima
                entity.Property(u => u.Name).HasMaxLength(100);
                entity.Property(u => u.PhotoUrl).HasMaxLength(500);
                entity.Property(u => u.Role).HasMaxLength(20).IsRequired(); // Role requerido

                // Relación User -> Orders (1 Usuario tiene Muchas Órdenes)
                entity.HasMany(u => u.Orders)
                      .WithOne(o => o.User) // Cada Orden pertenece a un Usuario
                      .HasForeignKey(o => o.UserId) // La clave foránea en Order es UserId
                      .OnDelete(DeleteBehavior.Restrict); // IMPIDE borrar un usuario si tiene órdenes asociadas

                // Relación User -> Company (Muchos Usuarios pertenecen a 1 Compañía, opcional)
                entity.HasOne(u => u.Company) // Un Usuario puede pertenecer a una Compañía
                      .WithMany(c => c.Employees) // Una Compañía tiene muchos Usuarios (empleados)
                      .HasForeignKey(u => u.CompanyId) // La clave foránea en User es CompanyId
                      .IsRequired(false) // No todos los usuarios pertenecen a una compañía (Clientes no)
                      .OnDelete(DeleteBehavior.SetNull); // Si se borra la compañía, el CompanyId del usuario se pone a NULL
            });

            // --- Configuración de Company ---
            modelBuilder.Entity<Company>(entity =>
            {
                 entity.HasIndex(c => c.Name).IsUnique(); // Nombre de compañía debe ser único
                 entity.Property(c => c.Name).HasMaxLength(100).IsRequired(); // Nombre requerido
                 entity.Property(c => c.Description).HasMaxLength(500);

                 // Relación Company -> Products (1 Compañía tiene Muchos Productos)
                 entity.HasMany(c => c.Products)
                       .WithOne(p => p.Company) // Cada Producto pertenece a una Compañía
                       .HasForeignKey(p => p.CompanyId) // La clave foránea en Product es CompanyId
                       .OnDelete(DeleteBehavior.Cascade); // Si se borra la compañía, se BORRAN EN CASCADA sus productos
            });

            // --- Configuración de Order ---
             modelBuilder.Entity<Order>(entity =>
            {
                 entity.Property(o => o.TotalPrice).HasColumnType("decimal(18,2)").IsRequired(); // Precio total requerido

                 // Relación Order -> OrderItems (1 Orden tiene Muchos Items)
                 entity.HasMany(o => o.OrderItems)
                       .WithOne(oi => oi.Order) // Cada Item pertenece a una Orden
                       .HasForeignKey(oi => oi.OrderId) // La clave foránea en OrderItem es OrderId
                       .OnDelete(DeleteBehavior.Cascade); // Si se borra la orden, se BORRAN EN CASCADA sus items
            });

            // --- Configuración de Product ---
             modelBuilder.Entity<Product>(entity =>
            {
                 entity.Property(p => p.Name).HasMaxLength(150).IsRequired(); // Nombre requerido
                 entity.Property(p => p.Description).HasMaxLength(1000);
                 entity.Property(p => p.Price).HasColumnType("decimal(18,2)").IsRequired(); // Precio requerido

                 // Relación Product -> OrderItems (1 Producto está en Muchos Items de Orden)
                 entity.HasMany(p => p.OrderItems)
                       .WithOne(oi => oi.Product) // Cada Item corresponde a un Producto
                       .HasForeignKey(oi => oi.ProductId) // La clave foránea en OrderItem es ProductId
                       .OnDelete(DeleteBehavior.Restrict); // IMPIDE borrar un producto si está referenciado en algún OrderItem
            });

             // --- Configuración de OrderItem ---
             modelBuilder.Entity<OrderItem>(entity =>
            {
                 entity.Property(oi => oi.PriceAtPurchase).HasColumnType("decimal(18,2)").IsRequired(); // Precio de compra requerido
            });
        }
    }
}

