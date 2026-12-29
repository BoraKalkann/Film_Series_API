using FilmSeries.Api.Security;
using FilmSeries.Application.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FilmSeries.Api.Controllers;

[Route("api/account")]
[ApiController]
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountController(IAccountService accounts, AccountLoginLimiter loginLimiter) : ControllerBase
{
    // __Host- öneki: tarayıcı cookie'yi yalnız HTTPS'te ve alt alan adlarına açılmamışsa kabul eder
    internal const string RefreshCookie = "__Host-refresh";

    [HttpPost("login")]
    [EnableRateLimiting(RateLimits.Login)]
    public async Task<ActionResult<AccountDto>> Login(LoginDto dto, CancellationToken cancellationToken)
    {
        if (loginLimiter.TryAcquire(dto.Username) is { } retryAfter)
        {
            Response.SetRetryAfter(retryAfter);
            return Problem(statusCode: StatusCodes.Status429TooManyRequests);
        }

        var signedIn = await accounts.LoginAsync(dto, cancellationToken);
        return signedIn is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Username or password is incorrect")
            : SignIn(signedIn);
    }

    [HttpPost("register")]
    [EnableRateLimiting(RateLimits.Register)]
    public async Task<ActionResult<AccountDto>> Register(RegisterDto dto, CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(dto, cancellationToken);
        return result.SignedIn is null
            ? ValidationProblem(new ValidationProblemDetails(result.Errors.ToDictionary()))
            : SignIn(result.SignedIn);
    }

    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimits.Refresh)]
    public async Task<ActionResult<AccountDto>> Refresh(CancellationToken cancellationToken)
    {
        // İptal edilebilir token verilmez: token değişip cevap gitmezse kullanıcı oturumunu kaybederdi
        var signedIn = Request.Cookies[RefreshCookie] is { } token ? await accounts.RefreshAsync(token, CancellationToken.None) : null;
        if (signedIn is not null)
            return SignIn(signedIn);

        DeleteCookie();
        return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Session is not valid, log in again");
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies[RefreshCookie] is { } token)
            await accounts.LogoutAsync(token, cancellationToken);
        DeleteCookie();
        return NoContent();
    }

    private AccountDto SignIn(SignedIn signedIn)
    {
        Response.Cookies.Append(RefreshCookie, signedIn.RefreshToken, CookieOptions(signedIn.SessionExpiresOn));
        return signedIn.Account;
    }

    private void DeleteCookie() => Response.Cookies.Delete(RefreshCookie, CookieOptions());

    private static CookieOptions CookieOptions(DateTime? expires = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expires
    };
}
