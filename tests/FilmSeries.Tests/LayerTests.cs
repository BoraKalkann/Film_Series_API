using System.Reflection;
using System.Xml.Linq;
using FilmSeries.Application.Actors;
using FilmSeries.Domain;
using FilmSeries.Infrastructure.Persistence;
using Xunit;

namespace FilmSeries.Tests;

/// <summary>Onion kuralı: bağımlılıklar yalnız içe doğru. Veritabanı gerektirmez.</summary>
public class LayerTests
{
    [Fact]
    public void Domain_hicbir_katmana_ve_framework_e_bagli_degil()
    {
        AssertNone(References(typeof(Actor).Assembly, "Domain"),
            "FilmSeries.", "EntityFrameworkCore", "AspNetCore");
    }

    [Fact]
    public void Application_yalniz_Domain_e_bagli()
    {
        var references = References(typeof(ActorService).Assembly, "Application");

        Assert.All(references.Where(r => r.StartsWith("FilmSeries.")), r => Assert.Equal("FilmSeries.Domain", r));
        AssertNone(references, "EntityFrameworkCore", "AspNetCore", "Npgsql");
    }

    [Fact]
    public void Infrastructure_Api_ye_bagli_degil()
    {
        AssertNone(References(typeof(ApplicationDbContext).Assembly, "Infrastructure"), "FilmSeries.Api");
    }

    // Derleyici kullanılmayan referansı assembly'den siler; bu yüzden csproj da okunur
    private static List<string> References(Assembly assembly, string layer)
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "src")))
            root = root.Parent;
        Assert.NotNull(root);

        var project = XDocument.Load(Path.Combine(root.FullName, "src", $"FilmSeries.{layer}", $"FilmSeries.{layer}.csproj"));
        var declared = project.Descendants()
            .Where(e => e.Name.LocalName is "ProjectReference" or "PackageReference" or "FrameworkReference")
            .Select(e => e.Attribute("Include")!.Value)
            // ProjectReference yol olarak yazılır: ..\FilmSeries.Domain\FilmSeries.Domain.csproj
            .Select(v => v.EndsWith(".csproj") ? Path.GetFileNameWithoutExtension(v.Replace('\\', '/')) : v);

        return assembly.GetReferencedAssemblies().Select(a => a.Name!).Concat(declared).ToList();
    }

    private static void AssertNone(List<string> references, params string[] forbidden) =>
        Assert.All(references, r => Assert.DoesNotContain(forbidden, f => r.Contains(f, StringComparison.OrdinalIgnoreCase)));
}
