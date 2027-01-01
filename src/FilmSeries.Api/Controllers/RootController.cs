using FilmSeries.Api.Http;
using FilmSeries.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FilmSeries.Api.Controllers;

public class RootDto : ResourceDto;

/// <summary>API'nin giriş kapısı: istemci yalnız bu adresi bilir, gerisini linklerden bulur.</summary>
[Route("api")]
[ApiController]
public class RootController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public ActionResult<RootDto> Get()
    {
        var root = new RootDto();
        root.Links["self"] = Url.LinkTo(nameof(Get));
        root.Links["actors"] = Url.LinkTo(nameof(ActorController.GetAll), controller: "Actor");
        root.Links["films"] = Url.LinkTo(nameof(FilmController.GetAll), controller: "Film");
        root.Links["comments"] = Url.LinkTo(nameof(CommentController.GetAll), controller: "Comment");
        if (User.Identity?.IsAuthenticated == true)
        {
            root.Links["logout"] = Url.LinkTo(nameof(AccountController.Logout), controller: "Account");
        }
        else
        {
            root.Links["login"] = Url.LinkTo(nameof(AccountController.Login), controller: "Account");
            root.Links["register"] = Url.LinkTo(nameof(AccountController.Register), controller: "Account");
            root.Links["refresh"] = Url.LinkTo(nameof(AccountController.Refresh), controller: "Account");
        }
        return root;
    }
}
