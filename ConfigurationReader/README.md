# ConfigurationReader

.NET 8 ConfigurationReader kutuphanesi PostgreSQL uzerindeki aktif konfigurasyonlari uygulama bazinda cache'ler ve `GetValue<T>(key)` ile tipli olarak okur.

## Kullanim

```csharp
var reader = new ConfigurationReader.ConfigurationReader(
    applicationName: "SERVICE-A",
    connectionString: "Host=localhost;Port=5432;Database=configurations;Username=postgres;Password=postgres",
    refreshTimerIntervalInMs: 30000);

var siteName = reader.GetValue<string>("SiteName");
```

## PostgreSQL

Tablo ve ornek kayitlar icin `database/schema.sql` dosyasini calistir.

Docker ile PostgreSQL ve RabbitMQ'yu birlikte baslatmak icin:

```bash
docker compose up -d
```

Eski Docker Compose kurulumlarinda:

```bash
docker-compose up -d
```

Bu komut PostgreSQL, RabbitMQ ve Admin MVC uygulamasini birlikte baslatir. Admin arayuzu:

```text
http://localhost:5062
```

RabbitMQ management arayuzu:

```text
http://localhost:15672
guest / guest
```

Varsayilan PostgreSQL connection string:

```text
Host=localhost;Port=5432;Database=configurations;Username=postgres;Password=postgres
```

## RabbitMQ

Constructor dokumandaki 3 parametre ile kalir. RabbitMQ ayarlari environment variable ile verilir:

- `CONFIGURATION_READER_RABBITMQ_URI`: varsayilan `amqp://guest:guest@localhost:5672/`
- `CONFIGURATION_READER_RABBITMQ_EXCHANGE`: varsayilan `configuration-reader.changes`
- `CONFIGURATION_READER_RABBITMQ_ENABLED`: `false` verilirse subscriber kapatilir

Admin/web API tarafinda bir konfigurasyon degistiginde ilgili servis cache'inin hemen yenilenmesi icin:

```csharp
using var publisher = new RabbitMqConfigurationChangePublisher();
publisher.Publish("SERVICE-A", "SiteName");
```

## Admin MVC UI

Konfigurasyonlari listelemek, isim ile client-side filtrelemek, yeni kayit eklemek ve kayit guncellemek icin:

```bash
dotnet run --no-launch-profile --project ConfigurationReader.Admin --urls http://localhost:5062
```

Adres: `http://localhost:5062`

Not: WPF client bir masaustu uygulamasidir; Docker Compose ile calistirilmaz. Windows uzerinde `dotnet run --project ConfigurationReader.WpfClient` veya uretilen exe ile calistirilir.

## WPF Client

ConfigurationReader kutuphanesini kullanan masaustu istemcisini calistirmak icin:

```bash
dotnet run --project ConfigurationReader.WpfClient
```

Ekranda `ApplicationName`, PostgreSQL connection string ve okunacak key/type listesi girilir. `Connect` ile kutuphane initialize edilir, `Refresh Values` ile listedeki degerler `GetValue<T>` uzerinden okunur.
