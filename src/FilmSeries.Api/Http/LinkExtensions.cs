using FilmSeries.Application;
using Microsoft.AspNetCore.Mvc;

namespace FilmSeries.Api.Http;

public static class LinkExtensions
{
    /// <summary>Adresi route'tan üretir. Uç bulunamazsa sessizce boş link dönmek yerine hata verir.</summary>
    public static LinkDto LinkTo(this IUrlHelper url, string action, object? values = null, string? controller = null) =>
        new(url.Action(action, controller, values) ?? throw new InvalidOperationException($"{controller} {action} ucu bulunamadı."));

    /// <summary>Listeye self, prev ve next linklerini ekler.</summary>
    public static void AddPageLinks<T>(this PageDto<T> page, IUrlHelper url, string action)
    {
        LinkDto To(int number) => url.LinkTo(action, new { page = number, pageSize = page.PageSize });

        page.Links["self"] = To(page.Page);
        if (page.Page > 1)
            page.Links["prev"] = To(page.Page - 1);
        if (page.HasNext)
            page.Links["next"] = To(page.Page + 1);
    }
}
