# Film ve Dizi API

Kullanıcıların film ve dizi verilerine erişip bu veriler üzerinde CRUD işlemleri yapabileceği bir REST API. ASP.NET Core (.NET 10), PostgreSQL, JWT ile kimlik doğrulama ve Swagger kullanır.

Henüz yapılmayanlar: film ve dizi uç noktaları, uç noktalarda yetkilendirme (şu an oyuncu ve yorum uç noktaları token istemeden çalışır), izleme geçmişi, yapay zekâ önerileri ve arayüz.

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

## Uç noktalar

| Yöntem | Yol | Açıklama |
| --- | --- | --- |
| POST | `/api/account/register` | Kayıt (parola en az 12 karakter), token döner |
| POST | `/api/account/login` | Giriş, token döner |
| GET | `/api/actors` | Oyuncuları listeler |
| GET | `/api/actors/{id}` | Tek oyuncu |
| POST | `/api/actors` | Oyuncu ekler |
| PUT | `/api/actors/{id}` | Oyuncu günceller |
| DELETE | `/api/actors/{id}` | Oyuncu siler |
| GET | `/api/comments` | Yorumları listeler |
| GET | `/api/comments/{id}` | Tek yorum |
| POST | `/api/comments/{actorId}` | Oyuncuya yorum ekler |
| PUT | `/api/comments/{id}` | Yorum günceller |
| DELETE | `/api/comments/{id}` | Yorum siler |
