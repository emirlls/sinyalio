# Sinyalio – API

**Sinyalio**, vatandaşların çevrelerindeki sorunları (yanmayan sokak lambası, yoldaki çukur, tekrarlayan internet kesintisi, taşan çöp konteyneri…) konumla bildirdiği ve bu bildirimlerin birlikte görünür hâle geldiği bir platformdur. Farklı kişilerden gelen benzer bildirimler kategori, yer ve zamana göre tek bir **sinyal** altında toplanır. Böylece tek tek şikâyetler yerine "bu sorunu kaç kişi, ne zamandır yaşıyor" sorusunun cevabı görünür olur.

Sinyalio resmî bir uygulama değildir ve kurum hesabı yoktur. Herkes aynı haritayı ve aynı sinyalleri görür.

Bu depo **ABP / .NET API**'sini içerir. React web istemcisi ayrı bir depodadır: [`sinyalio-ui`](https://github.com/emirlls/sinyalio-ui).

> Canlı: [sinyalio.emirleylek.com.tr](https://sinyalio.emirleylek.com.tr) · API: `sinyalio-api.emirleylek.com.tr`

## Ekran görüntüleri

Görüntüler yerel ortamda, Eskişehir için oluşturulmuş örnek verilerle alınmıştır.

| Ana sayfa | Keşfet |
| --- | --- |
| ![Ana sayfa](docs/screenshots/home.png) | ![Keşfet haritası](docs/screenshots/explore.png) |
| **Sinyal detayı** | **Moderasyon** |
| ![Sinyal detayı](docs/screenshots/signal.png) | ![Moderasyon kuyruğu](docs/screenshots/moderation.png) |
| **Platform paneli** | **Mobil** |
| ![Platform paneli](docs/screenshots/admin-dashboard.png) | <img src="docs/screenshots/mobile-signal.png" alt="Mobil sinyal detayı" width="280"> |

## Nasıl çalışır?

1. **Bildirim:** Vatandaş başlık, açıklama, kategori, gözlem zamanı ve haritada bir nokta seçer; isterse fotoğraf ekler. Bildirim önce taslak olarak kaydedilir, sonra gönderilir.
2. **Önce yayın (publish-first):** Gönderilen bildirim otomatik taramadan geçer. Kişisel veri, hakaret, kısa sürede çok sayıda gönderim (burst) ya da yeni hesap denetimi (probation) gibi bir işaret yoksa doğrudan yayına girer. İşaretlenenler moderasyon kuyruğuna düşer.
3. **Eşleştirme ve sinyal:** Yayınlanan bildirim aynı kategoride, yakın konumda ve yakın zamandaki açık bir sinyale eklenir (PostGIS mesafe sorgusu + `pg_trgm` metin benzerliği). Eşleşme yoksa yeni sinyal açılır. Eşik ve ağırlıklar moderatörler tarafından ayarlanabilir.
4. **Katılım:** Diğer vatandaşlar sinyale "ben de yaşıyorum", "hâlâ sürüyor", "çözüldü" ya da "ben yaşamadım" diye yanıt verir, sinyali takip eder. Belirli sayıda bağımsız katılımcıya ulaşan sinyal **Aktif**, yeterli "çözüldü" oyu alan sinyal **Çözüldü** olur.
5. **Gizlilik:** Kimlik ve tam konum paylaşılmaz. Haritada yaklaşık konum ve mahalle/ilçe/il yolu gösterilir.
6. **Bildirimler ve canlı güncelleme:** Takip edilen sinyallerin durumu değişince uygulama içi bildirim ve e-posta gönderilir. Açık sayfalar Server-Sent Events (`/api/app/live`) ile anlık güncellenir.

## Mimari

ABP Framework üzerinde, katmanlı DDD yaklaşımıyla kurulmuş modüler bir monolit:

```
host/
  Sinyalio.HttpApi.Host/           HTTP hattı, OpenIddict sunucusu, Swagger, CORS, rate limit, sağlık kontrolleri,
                                   veritabanı, kimlik, e-posta, seed ve EF Core migration'ları
src/
  Sinyalio.Domain.Shared/          sabitler, enum'lar, izin adları, yerelleştirme (tr, en)
  Sinyalio.Domain/                 aggregate'ler, domain servisleri (Reports, Signals, Moderation, Categories,
                                   Accounts), otomatik tarama kuralları, repository sözleşmeleri
  Sinyalio.Application.Contracts/  uygulama servisi arayüzleri, DTO'lar, izin tanımları
  Sinyalio.Application/            kullanım senaryoları, canlı olay yayını, bildirimler, arka plan işleri
  Sinyalio.EntityFrameworkCore/    DbContext eşlemeleri, repository'ler (NetTopologySuite ile PostGIS)
  Sinyalio.HttpApi/                controller'lar
tools/
  Sinyalio.AreaImport/             OpenStreetMap verisinden il / ilçe / mahalle sınırlarını içe aktaran araç
test/
  Sinyalio.Domain.Tests/           domain birim testleri
  Sinyalio.Application.Tests/      uygulama servisi testleri
  Sinyalio.EntityFrameworkCore.Tests/  gerçek PostGIS konteynerinde migration, sorgu ve seed testleri
deploy/                            VDS kurulum ve yayın betikleri, nginx yapılandırması
```

**Teknolojiler ve kararlar**

- **.NET 10, ABP 10.3**: modül sistemi, DI, Unit of Work, audit log, ayar ve izin altyapısı.
- **PostgreSQL 17 + PostGIS**: konum sorguları, alan sınırları, yakınlık eşleştirmesi. `pg_trgm` ile başlık benzerliği. Tüm tablo ve kolonlar `snake_case`.
- **Kimlik:** ABP Identity + OpenIddict (web istemcisi için password ve refresh-token akışları). Giriş için e-posta doğrulaması gerekir. Roller: `citizen` (varsayılan), `moderator`, `admin`.
- **Kötüye kullanım koruması:** kullanıcı başına ASP.NET rate limit politikaları (`ReportWrites`, `ParticipationWrites`), günlük bildirim limiti, burst taraması. Üretimde nginx tarafında ayrıca IP başına `limit_req`.
- **Arka plan işleri:** bildirim e-postaları, eski bildirimlerin ve rapor medyasının saklama süresi sonunda temizlenmesi.
- **Dosyalar:** ABP Blob Storing (dosya sistemi sağlayıcısı) ile bildirim fotoğrafları.
- **Yerelleştirme:** Türkçe ve İngilizce, kategori adları her iki dilde.

## Yerelde çalıştırma

Gereksinimler: .NET SDK 10 ve Docker.

```powershell
copy .env.example .env   # POSTGRES_PASSWORD ve ADMIN_PASSWORD değerlerini doldurun
docker compose up -d --build
```

API `http://127.0.0.1:5090` adresinde açılır (`/health`, `/health/ready`, `/connect/token`, `/swagger`). `admin` kullanıcısıyla `ADMIN_PASSWORD` parolasını kullanarak giriş yapılır. Debug derlemesinde e-postalar gönderilmez, loga yazılır.

API'yi IDE'den çalıştırmak için kendi PostGIS örneğinizi kullanın ve `ConnectionStrings__Default` ile `Database__MigrateOnStartup=true` ayarlayın.

## Testler

```powershell
dotnet test Sinyalio.slnx
```

`Sinyalio.EntityFrameworkCore.Tests` Testcontainers ile `postgis/postgis:17-3.5` konteyneri başlatır; Docker'ın çalışıyor olması gerekir.

## Migration

```powershell
$env:ConnectionStrings__Default = "Host=127.0.0.1;Port=5432;Database=sinyalio;Username=sinyalio;Password=..."
dotnet ef migrations add <Ad> -p host/Sinyalio.HttpApi.Host
```

## Yayına alma

`deploy/` klasörü, başka uygulamaların da çalıştığı tek bir Ubuntu VDS üzerinde yayın için hazırlanmıştır:

- `deploy.sh setup | api | web | all | status`: sunucu kurulumu, API imajının derlenip gönderilmesi, web paketinin yayınlanması.
- `docker-compose.prod.yml`: PostGIS ve API konteynerleri; portlar yalnızca loopback'e açılır.
- `server/nginx/`: TLS (Cloudflare Origin CA, Full strict), güvenlik başlıkları ve CSP, IP başına rate limit, SSE için tamponsuz `/api/app/live`.
- `server/*.sh`: yedekleme, Cloudflare IP senkronu, SMTP kurulumu ve gizli anahtar yenileme.

## Lisans

[MIT](LICENSE)
