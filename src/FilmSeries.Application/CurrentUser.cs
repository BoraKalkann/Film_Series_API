namespace FilmSeries.Application;

/// <summary>İsteği yapan kullanıcı; doğrulanmış token'dan okunur, istek gövdesinden asla alınmaz.</summary>
public record CurrentUser(string Id, bool IsAdmin);
