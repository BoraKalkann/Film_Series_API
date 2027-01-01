# Film ve Dizi API

Kullanıcıların film ve dizi verilerine erişip bu veriler üzerinde CRUD işlemleri yapabileceği bir REST API. ASP.NET Core (.NET 10), PostgreSQL, JWT ile kimlik doğrulama ve Swagger kullanır.

Henüz yapılmayanlar: film ve dizi uç noktaları, izleme geçmişi, yapay zekâ önerileri ve arayüz.

## Katmanlar

```
Api ─────────────┬──> Application ──> Domain
  │              │
  └──> Infrastructure
```

- `FilmSeries.Domain`: varlıklar. Hiçbir katmana bağlı değildir.
- `FilmSeries.Application`: servisler, DTO'lar, arayüzler. Yalnız Domain'e bağlıdır.
- `FilmSeries.Infrastructure`: EF Core, repository'ler, Identity, token. Application'a bağlıdır.
- `FilmSeries.Api`: controller'lar ve uygulama kurulumu. Application'a ve (servis kaydı için) Infrastructure'a bağlıdır.

Yeni bir özellik: varlık Domain'e, servis, DTO ve arayüz Application'a, arayüzün uygulaması Infrastructure'a, controller Api'ye yazılır.

## Kurulum

Gerekenler: .NET SDK 10.0.400 veya üstü (10.0 serisi, bkz. `global.json`) ve çalışan bir PostgreSQL 18.

Komutlar depo kökünde, sırayla çalıştırılır. Örneklerdeki `Username` ve `Password` değerlerini kendi PostgreSQL kurulumunuza göre değiştirin.

### 1. Veritabanını oluşturun

`psql` PATH'te değilse tam yoluyla çağırın (Windows'ta `C:\Program Files\PostgreSQL\18\bin\psql.exe`).

```
psql -h localhost -U postgres -c "CREATE DATABASE filmseries;"
```

### 2. Sırları tanımlayın

Bağlantı dizesi ve JWT anahtarı depoya yazılmaz, `user-secrets` ile saklanır. Anahtar en az 64 bayt olmalıdır.

```
dotnet user-secrets set "ConnectionStrings:Database" "Host=localhost;Database=filmseries;Username=postgres;Password=<parola>" --project src/FilmSeries.Api
```

Rastgele anahtar üretip kaydetmek için, PowerShell:

```powershell
$b = New-Object byte[] 64; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); dotnet user-secrets set "JWT:SigningKey" ([Convert]::ToBase64String($b)) --project src/FilmSeries.Api
```

bash:

```bash
dotnet user-secrets set "JWT:SigningKey" "$(openssl rand -base64 64 | tr -d '\r\n')" --project src/FilmSeries.Api
```

Bu ayarlardan biri eksikse ya da anahtar kısaysa uygulama açılışta, hangi ayarın sorunlu olduğunu söyleyen bir hatayla durur.

İlk admin hesabı için (isteğe bağlı; hiç admin yoksa uygulama açılırken oluşturulur):

```
dotnet user-secrets set "Admin:UserName" "<ad>" --project src/FilmSeries.Api
dotnet user-secrets set "Admin:Email" "<e-posta>" --project src/FilmSeries.Api
dotnet user-secrets set "Admin:Password" "<parola>" --project src/FilmSeries.Api
```

### 3. Tabloları oluşturun

`dotnet ef` uygulamanın sırlarını okumaz, bağlantı dizesi `--connection` ile verilir.

```
dotnet restore FilmSeries.slnx
dotnet tool restore
dotnet ef database update --project src/FilmSeries.Infrastructure --connection "Host=localhost;Database=filmseries;Username=postgres;Password=<parola>"
```

### 4. Çalıştırın

```
dotnet run --project src/FilmSeries.Api
```

Swagger: http://localhost:5126/swagger (yalnız Development ortamında açılır).

## Testler

Testler çalışan bir PostgreSQL ister. `TEST_DATABASE` bağlantı dizesinde `Database` bölümü **olmaz**; testler kendi veritabanlarını oluşturur, bu yüzden kullanıcının veritabanı oluşturma yetkisi olmalıdır.

PowerShell:

```powershell
$env:TEST_DATABASE = "Host=localhost;Username=postgres;Password=<parola>"
dotnet test FilmSeries.slnx
```

bash:

```bash
TEST_DATABASE="Host=localhost;Username=postgres;Password=<parola>" dotnet test FilmSeries.slnx
```

## Güvenlik

- **Oturum:** giriş iki token verir. Access token cevapta döner, 10 dakika yaşar ve `Authorization: Bearer` başlığıyla gönderilir. Refresh token yalnız `HttpOnly` cookie'de durur, her yenilemede değişir, oturum en geç 30 günde biter. Kullanılmış bir refresh token tekrar gelirse oturum kapanır.
- **Yetki:** her uç varsayılan olarak giriş ister. Girişsiz uç açmak için `[AllowAnonymous]` yazılır ve `AuthorizationTests` içindeki liste güncellenir.
- **Sınırlar:** adres ve hesap başına deneme sınırı vardır, aşılınca 429 döner. Sayılar `RateLimits` ayarından değişir. Sayaçlar bellektedir, uygulama tek kopya çalışmalıdır.

Ters proxy arkasında çalıştırmadan önce `ForwardedHeaders` ayarlanmalıdır; yoksa bütün kullanıcılar tek adres sayılır ve sınırı birlikte doldurur.

## API kuralları

- **Linkler:** cevaplar `application/hal+json` biçimindedir. `_links` yalnız o kullanıcının yapabileceği işlemleri içerir; `update` linki PUT, `delete` DELETE, `create` POST ile çağrılır. Giriş noktası `/api`.
- **Sürüm:** kaynak `ETag` başlığıyla döner. PUT ve DELETE bu değeri `If-Match` başlığında ister. Başlık yoksa 428, kayıt o arada değişmişse 412 döner; istemci kaydı yeniden okur.
- **Tekrar gönderme:** `[Idempotent]` işaretli POST'lar `Idempotency-Key` ister. Aynı anahtarla tekrar gelen istek yeni kayıt açmaz, ilk cevabı alır. Anahtar farklı bir istekte kullanılırsa 422 döner. Anahtarlar 24 saat saklanır.
- **Sayfalar:** `?page=1&pageSize=20`, sayfa en çok 50 kayıt. `next` linki yoksa son sayfadır.
- **Hatalar:** hepsi `application/problem+json`.

Sürüm ve tekrar gönderme şimdilik yalnız oyuncu uçlarında var.

## Uç noktalar

| Yöntem | Yol | Kim | Açıklama |
| --- | --- | --- | --- |
| GET | `/api` | Herkes | Giriş noktası, linkler |
| POST | `/api/account/register` | Herkes | Kayıt, oturum açar |
| POST | `/api/account/login` | Herkes | Giriş |
| POST | `/api/account/refresh` | Refresh cookie'si olan | Yeni access token |
| POST | `/api/account/logout` | Herkes | Oturumu kapatır |
| GET | `/api/actors`, `/api/actors/{id}` | Herkes | Oyuncular |
| POST, PUT, DELETE | `/api/actors`, `/api/actors/{id}` | Admin | Oyuncu ekler, günceller, siler |
| GET | `/api/films`, `/api/films/{id}` | Herkes | Filmler |
| POST, PUT, DELETE | `/api/films`, `/api/films/{id}` | Admin | Film ekler, günceller, siler |
| GET | `/api/comments`, `/api/comments/{id}` | Herkes | Yorumlar; `?actorId=` ile tek oyuncunun yorumları |
| POST | `/api/comments/{actorId}` | Giriş yapan | Oyuncuya yorum ekler |
| PUT | `/api/comments/{id}` | Yazarı | Yorumu günceller |
| DELETE | `/api/comments/{id}` | Yazarı ya da admin | Yorumu siler |
| GET | `/health` | Herkes | Uygulama ayakta mı |
