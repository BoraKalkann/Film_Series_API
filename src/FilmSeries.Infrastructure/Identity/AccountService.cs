using FilmSeries.Application.Abstractions;
using FilmSeries.Application.Accounts;
using Microsoft.AspNetCore.Identity;

namespace FilmSeries.Infrastructure.Identity;

public class AccountService(UserManager<User> users, ITokenService tokens) : IAccountService
{
    public async Task<AccountDto?> LoginAsync(LoginDto dto)
    {
        // Normalize edilmiş adla arar: "Emre" diye kaydolan "emre" yazarak da girer
        var user = await users.FindByNameAsync(dto.Username);
        if (user is null || !await users.CheckPasswordAsync(user, dto.Password))
            return null;

        return ToDto(user);
    }

    public async Task<RegisterResult> RegisterAsync(RegisterDto dto)
    {
        var user = new User { UserName = dto.Username, Email = dto.Email };

        var result = await users.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return new RegisterResult(null, result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));

        // Rol migration ile gelir; atanamıyorsa kurulum bozuktur, kullanıcının düzeltebileceği bir hata değildir
        var role = await users.AddToRoleAsync(user, "User");
        if (!role.Succeeded)
            throw new InvalidOperationException("Kullanıcıya rol atanamadı: " + string.Join("; ", role.Errors.Select(e => e.Description)));

        return new RegisterResult(ToDto(user), new Dictionary<string, string[]>());
    }

    private AccountDto ToDto(User user) => new(user.UserName!, user.Email!, tokens.CreateToken(user.UserName!, user.Email!));
}
