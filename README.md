# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Yavuz Çatalbaş
- B221200382

- **GitHub deposu** [cmade1/veteriner-klinik-yonetimi](https://github.com/cmade1/veteriner-klinik-yonetimi)

Bu veteriner klinik yönetimi projesi , tek bir veteriner kliniğinin hizmetlerini, hekim müsaitliğini, evcil hayvan kayıtlarını ve randevularını yönetir.

- **Üye** kendi hayvanlarını kaydeder, randevu alır ve aşı geçmişini takip eder.
- **Veteriner** kendisine atanan randevuları onaylar veya reddeder ve tamamlanan randevulara muayene notu girer.
- **Admin** klinik saatlerini, hizmetleri, hekimleri ve randevuları yönetir.

Uygulama ASP.NET Core MVC ve .NET 10 ile geliştirilecektir. Veriler EF Core üzerinden SQLite’ta tutulacak, kimlik doğrulama için ASP.NET Core Identity kullanılacaktır. MVC ekranları, REST API ve randevu oluşturabilen MCP araçları aynı servis kurallarını kullanacaktır.

## Yerelde çalıştırma

.NET 10 SDK ile proje klasöründe `dotnet run` komutunu çalıştırın ve [klinik ana sayfasını](http://localhost:5080) açın. İlk açılışta EF Core, migration dosyalarını uygulayarak SQLite veritabanını `App_Data/clinic.db` konumunda oluşturur. Ana sayfadaki örnek hizmetler bu veritabanından gelir.

### Yerel sunum hesabı

Herkese açık kayıt formu Üye hesabı açar. Geliştirme ortamında, ilk açılıştan önce yönergede verilen admin e-postasını ve demo parolasını PowerShell 7 ile yerel User Secrets ayarına ekleyebilirsiniz.

```powershell
dotnet user-secrets set "ClinicAdmin:Email" "ogrenci-numarasi@sakarya.edu.tr"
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
