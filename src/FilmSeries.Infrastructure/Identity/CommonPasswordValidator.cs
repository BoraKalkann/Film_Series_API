using Microsoft.AspNetCore.Identity;

namespace FilmSeries.Infrastructure.Identity;

/// <summary>Uzunluk şartını geçen ama tahmin listelerinin başında duran parolaları reddeder.</summary>
public class CommonPasswordValidator : IPasswordValidator<User>
{
    // Kaynak: NCSC 100k listesi (SecLists, MIT), 12 karakter ve üstü, küçük harfe çevrilmiş
    private static readonly HashSet<string> Common = Load();

    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user, string? password)
    {
        var tooCommon = password is not null && Common.Contains(password.ToLowerInvariant());
        var hasUserName = user.UserName is { Length: >= 4 } name && password?.Contains(name, StringComparison.OrdinalIgnoreCase) == true;

        return Task.FromResult(
            tooCommon ? Fail("PasswordTooCommon", "This password is too common.")
            : hasUserName ? Fail("PasswordContainsUserName", "Password can not contain the username.")
            : IdentityResult.Success);
    }

    private static IdentityResult Fail(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });

    private static HashSet<string> Load()
    {
        using var stream = typeof(CommonPasswordValidator).Assembly.GetManifestResourceStream("common-passwords.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
    }
}
