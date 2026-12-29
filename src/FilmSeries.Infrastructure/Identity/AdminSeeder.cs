using FilmSeries.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FilmSeries.Infrastructure.Identity;

public static class AdminSeeder
{
    /// <summary>
    /// Admin:UserName, Admin:Email ve Admin:Password verilmişse ve hiç admin yoksa ilk admini oluşturur.
    /// Var olan bir hesabı admin yapmaz: o adı bizden önce başkası almış olabilir.
    /// </summary>
    public static async Task SeedAdminAsync(this IServiceProvider services, IConfiguration configuration)
    {
        if (string.IsNullOrEmpty(configuration["Admin:UserName"]))
            return;

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        if ((await users.GetUsersInRoleAsync(Roles.Admin)).Count > 0)
            return;

        var admin = new User { UserName = configuration["Admin:UserName"], Email = JwtOptions.Required(configuration, "Admin:Email") };
        await using var transaction = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.BeginTransactionAsync();
        var result = await users.CreateAsync(admin, JwtOptions.Required(configuration, "Admin:Password"));
        if (!result.Succeeded)
            throw new InvalidOperationException("İlk admin oluşturulamadı: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        await AccountService.AddToRoleAsync(users, admin, Roles.Admin);
        await transaction.CommitAsync();
    }
}
