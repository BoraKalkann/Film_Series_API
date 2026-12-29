using FilmSeries.Application.Abstractions;
using FilmSeries.Application.Accounts;
using FilmSeries.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FilmSeries.Infrastructure.Identity;

public class AccountService(UserManager<User> users, SessionStore sessions, ITokenService tokens, ApplicationDbContext context) : IAccountService
{
    public async Task<SignedIn?> LoginAsync(LoginDto dto, CancellationToken cancellationToken)
    {
        // Normalize edilmiş adla arar: "Emre" diye kaydolan "emre" yazarak da girer
        var user = await users.FindByNameAsync(dto.Username);
        if (user is null)
        {
            // Aynı süreyi harca: cevabın hızı, kullanıcının var olup olmadığını ele vermesin
            users.PasswordHasher.HashPassword(new User(), dto.Password);
            return null;
        }
        if (!await users.CheckPasswordAsync(user, dto.Password))
            return null;

        return await SignInAsync(user, await sessions.StartAsync(user.Id, cancellationToken));
    }

    public async Task<RegisterResult> RegisterAsync(RegisterDto dto, CancellationToken cancellationToken)
    {
        var user = new User { UserName = dto.Username, Email = dto.Email };

        // Kullanıcı, rolü ve oturumu birlikte oluşur; yarıda kalırsa hiçbiri kalmaz
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, dto.Password);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Aynı ad ya da e-postayla aynı anda gelen iki kayıttan kaybeden
            result = IdentityResult.Failed(new IdentityError { Code = "DuplicateAccount", Description = "Username or email is already taken." });
        }
        if (!result.Succeeded)
            return new RegisterResult(null, result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));

        await AddToRoleAsync(users, user, Roles.User);
        var signedIn = await SignInAsync(user, await sessions.StartAsync(user.Id, cancellationToken));
        await transaction.CommitAsync(cancellationToken);
        return new RegisterResult(signedIn, new Dictionary<string, string[]>());
    }

    public async Task<SignedIn?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var session = await sessions.RotateAsync(refreshToken, cancellationToken);
        var user = session is null ? null : await users.FindByIdAsync(session.UserId);
        return user is null ? null : await SignInAsync(user, session!);
    }

    public Task LogoutAsync(string refreshToken, CancellationToken cancellationToken) => sessions.EndAsync(refreshToken, cancellationToken);

    /// <summary>Roller migration ile gelir; atanamıyorsa kurulum bozuktur, kullanıcının düzeltebileceği bir hata değildir.</summary>
    internal static async Task AddToRoleAsync(UserManager<User> users, User user, string role)
    {
        var result = await users.AddToRoleAsync(user, role);
        if (!result.Succeeded)
            throw new InvalidOperationException($"{role} rolü atanamadı: " + string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    // Roller her yenilemede veritabanından okunur: alınan yetki en geç access token ömrü kadar sonra düşer
    private async Task<SignedIn> SignInAsync(User user, IssuedSession session)
    {
        var token = tokens.CreateAccessToken(user.Id, user.UserName!, await users.GetRolesAsync(user));
        return new SignedIn(new AccountDto(user.UserName!, user.Email!, token), session.RefreshToken, session.ExpiresOn);
    }
}
