namespace FilmSeries.Application;

public enum Outcome { Ok, NotFound, Forbidden, VersionMismatch }

/// <summary>Başarısız olabilen işlemlerin sonucu. Value yalnız Outcome.Ok iken dolu.</summary>
public record Result<T>(Outcome Outcome, T? Value = default)
{
    public static implicit operator Result<T>(T value) => new(Outcome.Ok, value);
    public static implicit operator Result<T>(Outcome outcome) => new(outcome);
}
