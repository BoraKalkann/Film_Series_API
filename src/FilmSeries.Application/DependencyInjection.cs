using FilmSeries.Application.Actors;
using FilmSeries.Application.Comments;
using FilmSeries.Application.Films;
using Microsoft.Extensions.DependencyInjection;

namespace FilmSeries.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddScoped<ActorService>()
        .AddScoped<CommentService>()
        .AddScoped<FilmService>();
}
