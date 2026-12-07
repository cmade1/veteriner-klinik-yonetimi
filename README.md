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
