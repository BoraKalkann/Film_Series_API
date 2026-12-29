using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FilmSeries.Infrastructure.Persistence;

/// <summary>
/// Yalnız `dotnet ef` kullanır; böylece migration üretmek için uygulamanın sırları gerekmez.
/// Veritabanına uygularken adres `--connection` ile verilir.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql("Host=localhost;Database=filmseries").Options);
}
