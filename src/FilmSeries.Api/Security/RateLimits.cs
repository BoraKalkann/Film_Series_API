using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace FilmSeries.Api.Security;

/// <summary>
/// Sayılar "RateLimits" ayarından değiştirilebilir.
/// ponytail: sayaçlar bellekte; uygulama birden çok kopya çalışırsa her kopya ayrı sayar, o gün Redis gerekir.
/// </summary>
public class RateLimits
{
    public const string Login = "login", Register = "register", Refresh = "refresh";

    public int LoginPerIpIn5Minutes { get; set; } = 10;
    // Yüksek tutuldu: düşük olsaydı biri kasten yanlış deneyerek hesabın sahibini dışarıda bırakabilirdi
    public int LoginPerAccountInHour { get; set; } = 100;
    public int RegisterPerIpInHour { get; set; } = 20;
    public int RefreshPerIpInMinute { get; set; } = 60;
    public int AllPerIpInMinute { get; set; } = 300;

    public void Configure(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = (context, _) =>
        {
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                context.HttpContext.Response.SetRetryAfter(retryAfter);
            return ValueTask.CompletedTask; // Gövdeyi UseStatusCodePages ProblemDetails olarak yazar
        };
        options.AddPolicy(Login, PerIp(LoginPerIpIn5Minutes, TimeSpan.FromMinutes(5)));
        options.AddPolicy(Register, PerIp(RegisterPerIpInHour, TimeSpan.FromHours(1)));
        options.AddPolicy(Refresh, PerIp(RefreshPerIpInMinute, TimeSpan.FromMinutes(1)));
        options.GlobalLimiter = PartitionedRateLimiter.Create(PerIp(AllPerIpInMinute, TimeSpan.FromMinutes(1)));
    }

    private static Func<HttpContext, RateLimitPartition<string>> PerIp(int limit, TimeSpan window) =>
        context => RateLimitPartition.GetFixedWindowLimiter(ClientKey(context.Connection.RemoteIpAddress), _ => Window(limit, window));

    internal static FixedWindowRateLimiterOptions Window(int limit, TimeSpan window) => new() { PermitLimit = limit, Window = window };

    /// <summary>IPv6'da bir ev ya da sunucu en az bir /64 alır; tek tek adres saymak sınırı boşa çıkarır.</summary>
    public static string ClientKey(IPAddress? address)
    {
        if (address is null)
            return "bilinmiyor";
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8))
            : address.ToString();
    }
}

public static class RetryAfterExtensions
{
    public static void SetRetryAfter(this HttpResponse response, TimeSpan retryAfter) =>
        response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>Tek hesaba çok adresten yapılan denemeyi sınırlar. Ad kayıtlı olmasa da aynı sayar, böylece varlığı sızmaz.</summary>
public sealed class AccountLoginLimiter(RateLimits limits) : IDisposable
{
    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(name =>
        RateLimitPartition.GetFixedWindowLimiter(name, _ => RateLimits.Window(limits.LoginPerAccountInHour, TimeSpan.FromHours(1))));

    /// <returns>İzin varsa null, yoksa beklenecek süre.</returns>
    public TimeSpan? TryAcquire(string userName)
    {
        using var lease = _limiter.AttemptAcquire(userName.ToUpperInvariant());
        if (lease.IsAcquired)
            return null;
        return lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter) ? retryAfter : TimeSpan.FromHours(1);
    }

    public void Dispose() => _limiter.Dispose();
}
