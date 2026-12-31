using FilmSeries.Application.Abstractions;
using FilmSeries.Domain;
using FilmSeries.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FilmSeries.Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<User>(options), IUnitOfWork
{
    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();
    public DbSet<Film> Films => Set<Film>();
    public DbSet<Series> Series => Set<Series>();
    public DbSet<Actor> Actors => Set<Actor>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    public async Task<bool> TrySaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<CatalogItem>(e =>
        {
            e.HasDiscriminator<string>("Kind").HasValue<Film>("film").HasValue<Series>("series");
            e.Property<string>("Kind").HasMaxLength(10);
            e.Property(c => c.Rating).HasPrecision(3, 1);
            e.Property(c => c.Version).IsRowVersion();
            e.HasMany(c => c.Comments).WithOne(c => c.CatalogItem).HasForeignKey(c => c.CatalogItemId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<Film>().Property(f => f.ReleaseDate).HasColumnType("date");

        builder.Entity<Actor>(e =>
        {
            e.Property(a => a.Name).HasMaxLength(150);
            e.Property(a => a.Biography).HasMaxLength(500);
            e.Property(a => a.BirthDate).HasColumnType("date");
            // PostgreSQL'in gizli xmin sütunu: satır her yazıldığında değişir. EF her UPDATE ve DELETE'e "xmin hâlâ aynıysa" koşulunu ekler
            e.Property(a => a.Version).IsRowVersion();
            e.HasMany(a => a.Comments).WithOne(c => c.Actor).HasForeignKey(c => c.ActorId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Comment>(e =>
        {
            e.Property(c => c.Title).HasMaxLength(280);
            e.Property(c => c.Content).HasMaxLength(280);
            e.HasOne<User>().WithMany().HasForeignKey(c => c.AuthorId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_Comments_TekHedef", "num_nonnulls(\"ActorId\", \"CatalogItemId\") = 1"));
        });

        // Identity e-postayı yalnız kodda denetler; aynı anda gelen iki kaydı veritabanı keser
        builder.Entity<User>().HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
        builder.Entity<Session>(e =>
        {
            e.Property(s => s.SecretHash).HasMaxLength(32);
            e.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<IdempotencyRecord>(e =>
        {
            e.HasKey(r => new { r.UserId, r.Key });
            e.Property(r => r.Key).HasMaxLength(100);
            e.Property(r => r.RequestHash).HasMaxLength(32);
            e.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // ConcurrencyStamp sabit: verilmezse her model kuruluşunda değişir, EF durmadan yeni migration ister
        builder.Entity<IdentityRole>().HasData(
            new IdentityRole { Id = "1", Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "1" },
            new IdentityRole { Id = "2", Name = "User", NormalizedName = "USER", ConcurrencyStamp = "2" });
    }
}
