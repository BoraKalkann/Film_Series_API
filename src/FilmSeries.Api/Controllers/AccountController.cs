using FilmSeries.Application.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace FilmSeries.Api.Controllers;

[Route("api/account")]
[ApiController]
public class AccountController(IAccountService accounts) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<AccountDto>> Login(LoginDto dto)
    {
        var account = await accounts.LoginAsync(dto);
        return account is null
            ? Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Username or password is incorrect")
            : account;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AccountDto>> Register(RegisterDto dto)
    {
        var result = await accounts.RegisterAsync(dto);
        return result.Account is null
            ? ValidationProblem(new ValidationProblemDetails(result.Errors.ToDictionary()))
            : result.Account;
    }
}
