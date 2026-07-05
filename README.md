# ConfigurationReader

.NET 8 ile yazilmis, PostgreSQL uzerindeki aktif konfigurasyonlari uygulama bazinda okuyup cache'leyen bir konfigurasyon kutuphanesi ve onu kullanan ornek uygulamalar.

## Docker Compose ile Baslatma

Proje kok dizininde asagidaki komutlardan birini calistir:

```bash
docker-compose up -d --build
```

Yeni Docker Compose plugin kuruluysa:

```bash
docker compose up -d --build
```

Bu komut su servisleri baslatir:

| Servis | Aciklama | Adres |
| --- | --- | --- |
| `postgres` | Konfigurasyon kayitlarini tutan PostgreSQL | `localhost:5433` |
| `rabbitmq` | Cache refresh mesajlari icin message broker | `localhost:5672` |
| `rabbitmq-management` | RabbitMQ web arayuzu | `http://localhost:15672` |
| `admin` | MVC konfigurasyon yonetim arayuzu | `http://localhost:5062` |

RabbitMQ giris bilgileri:

```text
guest / guest
```

PostgreSQL host makineden baglanirken:

```text
Host=localhost;Port=5433;Database=configurations;Username=postgres;Password=postgres
```

Container icindeki Admin uygulamasi PostgreSQL'e Docker network uzerinden baglanir:

```text
Host=postgres;Port=5432;Database=configurations;Username=postgres;Password=postgres
```

Servisleri durdurmak icin:

```bash
docker-compose down
```

Veritabanini da sifirlamak istersen:

```bash
docker-compose down -v
```

## Proje Yapisi

| Proje | Tip | Aciklama |
| --- | --- | --- |
| `ConfigurationReader` | Class Library | Konfigurasyonlari PostgreSQL'den okuyan, cache'leyen ve `GetValue<T>` ile tipli deger donen kutuphane. |
| `ConfigurationReader.Admin` | ASP.NET Core MVC | Konfigurasyonlari listeleme, filtreleme, ekleme ve guncelleme arayuzu. |
| `ConfigurationReader.WpfClient` | WPF | Kutuphaneyi kullanan masaustu ornek uygulamasi. |
| `ConfigurationReader.Tests` | xUnit | Kutuphane icin birim testleri. |

## ConfigurationReader Kutuphanesi

Kutuphanenin constructor imzasi 3 parametredir:

```csharp
var reader = new ConfigurationReader.ConfigurationReader(
    applicationName: "SERVICE-A",
    connectionString: "Host=localhost;Port=5433;Database=configurations;Username=postgres;Password=postgres",
    refreshTimerIntervalInMs: 30000);
```

Deger okuma:

```csharp
var siteName = reader.GetValue<string>("SiteName");
var maxItemCount = reader.GetValue<int>("MaxItemCount");
var isBasketEnabled = reader.GetValue<bool>("IsBasketEnabled");
var ratio = reader.GetValue<double>("SomeDoubleValue");
```

Davranis:

- Sadece verilen `ApplicationName` icin aktif konfigurasyonlari okur.
- `string`, `int`, `double`, `bool` tiplerini destekler.
- Storage gecici olarak erisilemez olursa mevcut cache korunur.
- Belirlenen interval ile PostgreSQL tekrar kontrol edilir.
- RabbitMQ mesaji gelirse cache timer beklenmeden yenilenir.

## PostgreSQL

Tablo ve ornek veriler:

```text
database/schema.sql
```

Compose ilk kez calistiginda bu script otomatik uygulanir. Mevcut volume varsa script tekrar calismaz. Veritabani sifirdan kurulsun istersen:

```bash
docker-compose down -v
docker-compose up -d --build
```

Tablodaki tekillik `application_name + name` uzerindendir. Bu nedenle `SERVICE-A/SiteName` ve `SERVICE-B/SiteName` ayni anda bulunabilir.

## RabbitMQ

RabbitMQ ayarlari environment variable ile override edilebilir. Zorunlu degildir.

| Degisken | Varsayilan | Aciklama |
| --- | --- | --- |
| `CONFIGURATION_READER_RABBITMQ_ENABLED` | `true` | `false` verilirse subscriber kapatilir. |
| `CONFIGURATION_READER_RABBITMQ_URI` | `amqp://guest:guest@localhost:5672/` | RabbitMQ baglanti adresi. |
| `CONFIGURATION_READER_RABBITMQ_EXCHANGE` | `configuration-reader.changes` | Cache refresh mesajlari icin exchange adi. |

Docker Compose icinde Admin uygulamasi su adresi kullanir:

```text
amqp://guest:guest@rabbitmq:5672/
```

Admin uygulamasi bir kayit eklediginde veya guncellediginde ilgili uygulama icin refresh mesaji yayinlar.

Manuel publish ornegi:

```csharp
using var publisher = new RabbitMqConfigurationChangePublisher();
publisher.Publish("SERVICE-A", "SiteName");
```

## Admin MVC Uygulamasi

Docker ile calisiyorsa:

```text
http://localhost:5062
```

Local .NET ile calistirmak icin:

```bash
dotnet run --no-launch-profile --project ConfigurationReader.Admin --urls http://localhost:5062
```

Ozellikler:

- Tum konfigurasyonlari listeler.
- Client-side `Name` filtresi vardir.
- Yeni kayit ekler.
- Mevcut kayitlari gunceller.
- `updated_at` uzerinden optimistic concurrency kontrolu yapar.
- Degisiklikten sonra RabbitMQ refresh mesaji yayinlar.

## WPF Client

WPF client masaustu GUI uygulamasidir; Docker Compose ile calistirilmaz.

Calistirmak icin:

```bash
dotnet run --project ConfigurationReader.WpfClient
```

Ekranda su alanlar bulunur:

- `ApplicationName`
- PostgreSQL connection string
- refresh interval
- okunacak key/type listesi

`Connect` ile `ConfigurationReader` kutuphanesi initialize edilir. `Refresh Values` ile listedeki key'ler `GetValue<T>` uzerinden okunup ekranda gosterilir.

Docker PostgreSQL'e host makineden baglanacaksan WPF connection string'i:

```text
Host=localhost;Port=5433;Database=configurations;Username=postgres;Password=postgres
```

## Testler

Birim testleri calistirmak icin:

```bash
dotnet test
```

Build almak icin:

```bash
dotnet build
```

## Faydali Docker Komutlari

Calisan container'lari gormek:

```bash
docker-compose ps
```

Loglari izlemek:

```bash
docker-compose logs -f
```

Sadece Admin loglari:

```bash
docker-compose logs -f admin
```

Sadece PostgreSQL loglari:

```bash
docker-compose logs -f postgres
```

Sadece RabbitMQ loglari:

```bash
docker-compose logs -f rabbitmq
```
