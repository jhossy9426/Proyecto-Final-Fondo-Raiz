using ClientsService.Models;
using Microsoft.EntityFrameworkCore;

namespace ClientsService.Data;

public class ClientsDbContext : DbContext
{
    public ClientsDbContext(DbContextOptions<ClientsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Property> Properties => Set<Property>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Client>(entity =>
        {
            entity.HasIndex(c => c.DocumentId).IsUnique();
            entity.Property(c => c.FullName).HasMaxLength(200);
            entity.Property(c => c.EmploymentType).HasMaxLength(50);
        });

        modelBuilder.Entity<Property>(entity =>
        {
            entity.HasOne(p => p.Client)
                  .WithMany(c => c.Properties)
                  .HasForeignKey(p => p.ClientId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.Property(p => p.Alias).HasMaxLength(150);
            entity.Property(p => p.Type).HasMaxLength(50);
            entity.Property(p => p.City).HasMaxLength(100);
            entity.Property(p => p.Country).HasMaxLength(100);
        });
    }
}
