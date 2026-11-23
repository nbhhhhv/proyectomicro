using Microsoft.EntityFrameworkCore;

namespace Proyecto.Models;

public class ProyectoContext : DbContext
{
    public ProyectoContext(DbContextOptions<ProyectoContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>(e =>
        {
            e.Property(u => u.Name).HasMaxLength(100).IsRequired();
            e.Property(u => u.Email).HasMaxLength(190).IsRequired();
            e.Property(u => u.Password).HasMaxLength(100).IsRequired();
            e.HasIndex(u => u.Email).IsUnique();
        });

        mb.Entity<RefreshToken>(e =>
        {
            e.Property(r => r.TokenHash).HasMaxLength(64).IsRequired();
            e.HasIndex(r => r.UserId).IsUnique(); // un solo refresh token por usuario
            e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Folder>(e =>
        {
            e.Property(f => f.Name).HasMaxLength(200).IsRequired();
            e.HasOne(f => f.Parent).WithMany().HasForeignKey(f => f.ParentId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.Owner).WithMany().HasForeignKey(f => f.OwnerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<StoredFile>(e =>
        {
            e.Property(f => f.Name).HasMaxLength(200).IsRequired();
            e.Property(f => f.Extension).HasMaxLength(50).IsRequired();
            e.Property(f => f.ContentType).HasMaxLength(200).IsRequired();
            e.Property(f => f.StoragePath).HasMaxLength(300).IsRequired();
            e.HasOne(f => f.Folder).WithMany().HasForeignKey(f => f.FolderId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.Owner).WithMany().HasForeignKey(f => f.OwnerId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }

    // Fecha de creación y de última modificación de los usuarios.
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<User>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
