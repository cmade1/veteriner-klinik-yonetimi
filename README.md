# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci numarası** B221200382
- **Adı soyadı** Yavuz Çatalbaş
- **GitHub** [cmade1/veteriner-klinik-yonetimi](https://github.com/cmade1/veteriner-klinik-yonetimi)

## Projenin amacı

Bu bireysel proje, tek bir veteriner kliniğinde randevu ve hasta takibini bir araya getirir. Hayvan sahibi, kayıtlı hayvanı için hizmet ve tarih seçerek uygun hekimleri görür. Klinik, randevu talebinden muayene notuna kadar aynı kayıt üzerinden süreci takip eder.

| Rol | Yetkiler |
| --- | --- |
| Üye | Birden fazla hayvan kaydeder. Kendi hayvanlarının profillerini yönetir, aşı geçmişini ve yaklaşan dozları görür. Randevu alır, bekleyen randevusunu düzenler veya siler. Tamamlanan muayenenin notunu okur. |
| Veteriner | Yalnızca kendisine atanan randevuları görür. Bekleyen talebi onaylar veya reddeder. Başlangıç saati gelen onaylı randevuyu muayene notuyla tamamlar. |
| Admin | Klinik saatlerini, hizmetleri, hekim hesaplarını, uzmanlıkları, hizmet atamalarını ve hekim müsaitliğini yönetir. Aşı kayıtlarını düzenler, randevu taleplerini değerlendirir ve hizmet raporunu görüntüler. |

## Randevu kuralları

1. [AppointmentBooking](Services/AppointmentBooking.cs), seçilen hizmeti sunan hekimleri bulur. Klinik ile hekimin ortak çalışma aralığında 15 dakika arayla başlangıç saatleri üretir. Hizmetin tamamı çalışma aralığına sığmalıdır.
2. Aynı hekim veya aynı hayvan için saatler çakışamaz. Örneğin 10.00–10.30 doluysa 10.15 seçilemez. Başka engel yoksa 10.30 seçilebilir.
3. Kayıt sırasında sistem aynı veritabanı işlemi içinde müsaitliği, süreyi ve ücreti yeniden kontrol eder. Randevu **Bekliyor** durumunda oluşur. Reddedilen kayıt geçmişte kalır ve saati serbest bırakır.
4. [AppointmentRecords](Services/AppointmentRecords.cs) rolü, kayıtla ilişkiyi, güncel durumu ve sürümü kontrol eder. Üye saat değiştirdiyse eski ekran üzerinden onay verilemez. Tamamlanan kayıttaki not korunur.

## Teknolojiler ve doğrulama

- C#, ASP.NET Core MVC (.NET 10), Razor ve ASP.NET Core Identity
- SQLite, Entity Framework Core Code First, migration ve LINQ
- HTML5, CSS, Bootstrap 5, JavaScript ve jQuery
- ModelContextProtocol.AspNetCore ile Streamable HTTP üzerinden MCP

[İstemci kodu](wwwroot/js/clinic.js) parola tekrarını, çalışma saati sırasını ve sonraki aşı tarihini denetler. Sunucu form modellerini ve iş kurallarını ayrıca doğrular. Üye erişiminde adres çubuğundaki ID, oturumdaki kullanıcının kayıtları içinde aranır.

## Veritabanı ve ER diyagramı

![Klinik tabloları, anahtarlar ve ilişki çoklukları](docs/clinic-er.png)

[Ölçeklenebilir diyagram](docs/clinic-er.svg) · [EF Core modeli](Data/ClinicDbContext.cs) · [Migration dosyaları](Data/Migrations)

Diyagram klinik tablolarını ve Identity kullanıcı hesabıyla ilişkilerini gösterir. Identity’nin rol ve oturum tabloları sadeleştirme amacıyla çizim dışında bırakılmıştır. `0..*` sıfır veya daha fazla kaydı, `0..1` en fazla bir kaydı ifade eder.

- `Pets.OwnerId` hayvanı sahibine bağlar. Tür, ırk, doğum tarihi ve gram cinsinden ağırlık hayvan profilinde saklanır. Her aşı kaydı bir hayvana bağlıdır.
- `Veterinarians.UserId` hekim hesabını tanımlar. Bir hekim birden fazla hizmet verebilir. Aynı hizmeti farklı hekimler sunabilir. Bu eşleşmeler `VeterinarianServices` ara tablosundadır.
- `WorkHours.VeterinarianId` boşsa saat aralığı kliniğe, doluysa ilgili hekime aittir. Haftanın her günü için ayrı aralık tanımlanabilir.
- `Appointments` hayvanı, hizmeti ve hekimi birbirine bağlar. Başlangıç ve bitiş UTC olarak saklanır, ekranda İstanbul saatine çevrilir. Randevu anındaki süre ve kuruş cinsinden ücret saklandığı için tarife değişikliği geçmiş kayıtları etkilemez.

## Uygulama ekranları

| Üye ve hasta takibi | Randevu ve muayene |
| --- | --- |
| ![Hayvan profili ve aşı geçmişi](docs/screenshots/pet-record-desktop.png) | ![Hekimlere göre uygun saatler](docs/screenshots/appointment-slots-desktop.png) |
| ![Hekimin muayene notu](docs/screenshots/examination-note-desktop.png) | ![Yönetim paneli ve ciro raporu](docs/screenshots/admin-report-1440.png) |

[Üye kaydı](docs/screenshots/identity-desktop.png) · [Mobil aşı geçmişi](docs/screenshots/vaccination-history-mobile.png) · [Tamamlanan muayene](docs/screenshots/completed-appointment-mobile.png) · [Mobil rapor](docs/screenshots/admin-report-390.png)

## REST API ve hizmet raporu

[ClinicApiController](Controllers/ClinicApiController.cs) oturum açmış kullanıcılara JSON döndürür. LINQ sorguları, sonuçları [DTO sınıflarına](Models/ClinicApiDtos.cs) aktarır. Örneğin randevu listesinde kullanıcı hesabı ve muayene notu bulunmaz.

| GET adresi | Erişim ve sonuç |
| --- | --- |
| `/api/veterinerler` | Üç rol de hekimleri görür. `?hizmetId=1` filtresi yalnızca o hizmeti verenleri listeler. |
| `/api/hizmetler` | Üç rol de hizmetlerin süresini ve TL ücretini görür. |
| `/api/randevular` | Üye kendi hayvanlarına ait kayıtları, hekim kendisine atananları, admin tüm kayıtları görür. |
| `/api/raporlar/hizmetler` | Admin her hizmet için randevu sayısını, tamamlanan sayısını ve ciroyu görür. |

Yönetim panelindeki **Raporu getir** düğmesi son adrese jQuery ile istek gönderir. Aynı istek admin oturumu açıkken tarayıcıda da denenebilir.

```http
GET /api/raporlar/hizmetler HTTP/1.1
Host: localhost:5080
Accept: application/json
```

Örnek test verisiyle yanıt (`200 OK`, `application/json`)

```json
[
  { "hizmetId": 2, "hizmet": "Aşı kontrolü", "randevuSayisi": 0, "tamamlananSayisi": 0, "ciroTl": 0 },
  { "hizmetId": 3, "hizmet": "Diş kontrolü", "randevuSayisi": 0, "tamamlananSayisi": 0, "ciroTl": 0 },
  { "hizmetId": 1, "hizmet": "Genel muayene", "randevuSayisi": 5, "tamamlananSayisi": 2, "ciroTl": 720.5 }
]
```

Raporda tüm tarihlerdeki mevcut randevular sayılır. Örnekte tamamlanan iki muayenenin bedeli 120,50 TL ve 600,00 TL’dir. Ciro 720,50 TL olur. Bekleyen, onaylanan ve reddedilen randevular ciroya girmez. Ödeme takibi yapılmaz.

Geçersiz filtre **400**, oturumsuz istek **401**, yetkisiz rapor isteği **403**, bulunmayan hizmet kimliği **404** döndürür.

## Yerelde çalıştırma

.NET 10 SDK ile proje klasöründe `dotnet run` komutunu çalıştırın ve [klinik ana sayfasını](http://localhost:5080) açın. İlk açılışta EF Core, migration dosyalarını uygulayarak SQLite veritabanını `App_Data/clinic.db` konumunda oluşturur. Ana sayfadaki örnek hizmetler bu veritabanından gelir.

### Yerel sunum hesabı

Herkese açık kayıt formu Üye hesabı açar. Geliştirme ortamında, ilk açılıştan önce yönergede verilen admin e-postasını ve demo parolasını PowerShell 7 ile yerel User Secrets ayarına ekleyebilirsiniz.

```powershell
dotnet user-secrets set "ClinicAdmin:Email" "b221200382@sakarya.edu.tr"
@{ ClinicAdmin = @{ Password = (Read-Host "Yönergedeki demo parolası" -MaskInput) } } |
    ConvertTo-Json -Compress | dotnet user-secrets set
dotnet run
```

İlk açılış Admin, Veteriner ve Üye rollerini hazırlar. Demo hesabıyla giriş yaptığınızda menüde **Yönetim** görünür. Sonraki açılışlarda mevcut hesap ve parola korunur.

## MCP ile üye işlemleri

Uygulama Streamable HTTP üzerinden `/mcp` adresinde dört araç sunar. Araçları denemek için ücretli bir yapay zekâ hesabı gerekmez.

| Araç | İşlev | Inspector kanıtı |
| --- | --- | --- |
| `randevu_secenekleri` | Üyenin hayvanlarını ve klinik hizmetlerini ID’leriyle listeler. | [Seçenekler](docs/screenshots/mcp-options.png) |
| `asi_takvimi` | Seçilen hayvanın aşı geçmişini ve yaklaşan dozlarını gösterir. | [Aşı takvimi](docs/screenshots/mcp-vaccinations.png) |
| `uygun_saatler` | Hayvan, hizmet ve tarih için uygun hekimleri, saatleri, süreyi ve ücreti getirir. | [Uygun saatler](docs/screenshots/mcp-slots.png) |
| `randevu_olustur` | Seçilen saati ve güncel koşulları yeniden denetleyip bekleyen randevu kaydeder. | [Randevu oluşturma](docs/screenshots/mcp-booking.png) |

### Inspector ile yerel deneme

1. MVC uygulamasında üye hesabıyla giriş yapın. Hayvan ekleyin. Randevu denemesi için admin hesabıyla ilgili hizmete hekim atayın ve aynı gün için klinik ile hekim saatlerini tanımlayın.
2. Üye hesabında **Randevular > MCP bağlantısı > Yeni sekmede anahtar oluştur** yolunu izleyin. Yalnızca `accessToken` değerini alın. Anahtar 15 dakika geçerlidir. Oturumu kapatmak bu süreyi kısaltmaz. Anahtarı paylaşmayın.
3. Ayrı bir PowerShell 7 penceresinde aşağıdaki komutları çalıştırın. Node.js 22.23.4 ile Inspector 2.19.0 kullanıldı. Uygulamanın portu farklıysa adresi değiştirin. Komut geçici bir yapılandırma dosyası oluşturur. Inspector’ı kapattıktan sonra dosyanın silindiğini kontrol edin.

```powershell
$config = New-TemporaryFile
try {
    $key = Read-Host "Üye erişim anahtarı" -MaskInput
    $clinic = @{ type = "http"; url = "http://localhost:5080/mcp"; headers = @{ Authorization = "Bearer $key" } }
    @{ mcpServers = @{ Klinik = $clinic } } | ConvertTo-Json -Depth 5 | Set-Content $config.FullName
    npx --yes @modelcontextprotocol/inspector@2.19.0 --web --config $config.FullName --server Klinik
} finally {
    Remove-Variable key, clinic -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $config.FullName
}
```

4. Inspector’da **Klinik** bağlantısını açın. **Tools** sekmesinde önce `randevu_secenekleri` aracını çalıştırın. Dönen `hayvanId` ve `hizmetId` değerleriyle `uygun_saatler` aracına ileri bir tarih girin (YYYY-MM-DD).
5. Randevu oluşturmak için aynı seçimlere `hekimId`, İstanbul saatiyle `saat` (HH:mm), `sureDakika` ve `ucretKurus` ekleyin. **Execute Tool** gerçek kayıt oluşturur. Sonucu [üye ekranında](docs/screenshots/mcp-access-1440.png) kontrol edin. Çakışma veya fiyat değişikliğinde güncel saatleri tekrar sorgulayın.

### Inspector ekran görüntüleri

Aşağıdaki örnekte üye önce kayıtlı hayvanı ve hizmeti seçer. Aşı takvimini ve uygun saatleri sorguladıktan sonra randevu oluşturur. Görüntüler geçici veritabanı ve örnek hesaplarla alınmıştır.

| Hayvan ve hizmet seçimi | Aşı takvimi |
| --- | --- |
| ![Inspector seçenek listesi](docs/screenshots/mcp-options.png) | ![Inspector aşı sorgusu](docs/screenshots/mcp-vaccinations.png) |
| **Uygun saatler** | **Bekleyen randevu oluşturma** |
| ![Inspector saat sorgusu](docs/screenshots/mcp-slots.png) | ![Inspector kayıt sonucu](docs/screenshots/mcp-booking.png) |
