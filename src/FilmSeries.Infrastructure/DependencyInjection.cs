using FilmSeries.Application.Abstractions;
using FilmSeries.Application.Accounts;
using FilmSeries.Infrastructure.Identity;
using FilmSeries.Infrastructure.Persistence;
using FilmSeries.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FilmSeries.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = JwtOptions.Required(configuration, "ConnectionStrings:Database");
        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IIdempotencyStore, IdempotencyStore>();
        services.AddScoped<IActorRepository, ActorRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<IFilmRepository, FilmRepository>();

        services.AddIdentityCore<User>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // Uzunluk + yaygın parola listesi; "bir rakam bir sembol" şartı insanı tahmin edilebilir kalıba iter
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddPasswordValidator<CommonPasswordValidator>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddSingleton(JwtOptions.FromConfiguration(configuration));
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<SessionStore>();
        services.AddScoped<IAccountService, AccountService>();

        return services;
    }
}
