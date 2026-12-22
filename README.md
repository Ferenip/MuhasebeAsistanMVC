# MuhasebeAsistan — Ön Muhasebe & Yerel Finans Analiz Platformu

**MuhasebeAsistan**, küçük ve orta ölçekli işletmelerin gelir-gider hareketlerini, müşteri/tedarikçi (cari hesap) bakiyelerini ve ödeme hatırlatıcılarını yönettiği; verileri dış servislere göndermeden analiz eden **Yerel Finans Asistanı**, **Excel Raporlama** ve **Gizlilik Odaklı Yönetim Paneli** sunan katmanlı bir **ASP.NET Core MVC (.NET 10)** web uygulamasıdır.

---

## Öne Çıkan Özellikler

- **Finansal Dashboard & Grafikler:** Aylık gelir, gider, net kâr/zarar ve acil borç kartları; `Chart.js` ile son 6 aylık karşılaştırmalı grafikler ve profil bazlı günlük/haftalık/aylık kazanç serileri.
- **Mali Hareketler & Cari Hesaplar:** Gelir/gider ve müşteri/tedarikçi yönetimi, çoklu filtreleme, güvenli sıralama, sayfalama ve ilişkisel bütünlük kontrolleri.
- **Ödeme Hatırlatıcıları & Otomatik SMTP Bildirimi:** Vadesi yaklaşan borçlar için üst çubuk zil rozeti (`IAsyncActionFilter`) ve kayıtlı e-postaya otomatik HTML hatırlatma maili.
- **Yerel Finans Asistanı (Strategy Pattern):** Harici LLM/API bağımlılığı olmadan çalışan, öncelik sıralı 9 analiz modülü (*Bugün, Ay Karşılaştırma, Borç, Kategori, Cari, Tavsiye, Genel Özet, Gelir, Gider*) ve çoklu sohbet geçmişi.
- **Güvenli Excel Raporlama (`ClosedXML`):** Diske yazmadan RAM üzerinde üretilen, **Excel Formula Injection** korumalı 3 sekmeli (*Finansal Özet*, *Mali Hareketler*, *Ödeme Hatırlatıcıları*) `.xlsx` çıktısı.
- **Gizlilik Odaklı Admin Paneli:** İşletmelerin mali tutarlarına erişmeden yalnızca anonim sistem metriklerini (`COUNT`), kullanıcı hesap durumlarını/rollerini ve ortak kategorileri yöneten ayrı yönetim arayüzü.
- **Modern Arayüz:** `IBM Plex Sans & Mono` tipografisi, Aydınlık / Koyu (Light / Dark) tema desteği ve daraltılabilir duyarlı (responsive) sol menü.

---

## Mimari ve Teknoloji Yığını

| Katman / Alan | Teknoloji & Yaklaşım |
| :--- | :--- |
| **Çatı (Framework)** | C#, ASP.NET Core MVC (`.NET 10`), Razor Views |
| **Mimari** | Katmanlı Mimari (`Controllers` → `Services` → `Repositories` → `Data`), Modüler DI (`Extensions/`) |
| **Veri Erişimi** | Saf ADO.NET (`Microsoft.Data.SqlClient` 8.0) + SQL Server (`DbHelper`, `SorguFiltresi`, `SqlTransaction`) |
| **Tasarım Desenleri** | Repository Pattern, Service Layer, Strategy Pattern (`IAsistanAnalizi`), Result Pattern (`IslemSonucu`) |
| **Ön Yüz (Frontend)** | Bootstrap 5, Bootstrap Icons, Chart.js 4, Custom CSS Variables (Light/Dark Mode), ES6 JavaScript |
| **Raporlama & E-posta** | `ClosedXML` (bellek içi `.xlsx`), `System.Net.Mail` (`SmtpClient`) |

```
├── Database/
│   └── setup.sql    # SQL Server tablo şeması, kısıtlar ve demo başlangıç (seed) betiği
└── MuhasebeAsistanMVC/
    ├── Common/          # Standart servis sonuç nesnesi (IslemSonucu)
    ├── Controllers/     # İnce HTTP katmanı (Auth, Panel, Islemler, Cariler, Hatirlaticilar, Asistan, Profil, Admin)
    ├── Data/            # ADO.NET sarmalayıcısı (DbHelper), SqlExtensions, SorguFiltresi, DatabaseInitializer
    ├── Extensions/      # Modül bazlı DI kayıtları, oturum/rate-limit ve güvenlik başlığı middleware uzantıları
    ├── Filters/         # Üst bar yaklaşan ödeme bildirimi filtresi (YaklasanBildirimFilter)
    ├── Repositories/    # Yalnızca parametreli SQL sorgularını barındıran veri erişim sınıfları
    ├── Services/        # İş kuralları, güvenlik servisleri ve Services/Asistan/ kural motoru
    ├── ViewModels/      # Ekran ve form doğrulama modelleri
    ├── Views/           # Razor görünümleri (_UserLayout, _AdminLayout, _AuthLayout ve modül ekranları)
    └── wwwroot/         # Tema destekli site.css, site.js ve vektörel marka varlıkları
```

---

## Uygulanan Güvenlik Önlemleri

- **Şifre Güvenliği:** `PasswordHasher` ile **PBKDF2-HMAC-SHA512 + rastgele Salt** hashleme ve Türkçe karakter destekli güçlü şifre politikası.
- **Oturum & Anlık İptal:** `HttpOnly`, `SameSite=Lax`, canlı ortamda `Secure=Always` çerez politikası; `OnValidatePrincipal` ile pasife alınan veya silinen kullanıcının oturumunun bir sonraki istekte anında düşürülmesi.
- **Çift Yönlü RBAC & IDOR Koruması:** `[Authorize(Roles = "Kullanici")]` ve `[Authorize(Roles = "Admin")]` ile kesin rol ayrımı; `KullaniciId` değerinin yalnızca imzalı Cookie Claim'inden okunması ve ilişkili `CariId` / `SohbetId` sahiplik doğrulaması.
- **Güvenli OTP & Şifre Kurtarma:** Kriptografik rastgele (`RandomNumberGenerator`) 6 haneli kod, veritabanında `SHA-256` hash saklama, zamanlama saldırısına karşı `CryptographicOperations.FixedTimeEquals`, 60 sn bekleme süresi, 5 hatalı deneme sınırı ve şifre hash parmak izine bağlı tek kullanımlık **Data Protection** token'ları.
- **Brute-Force Koruması:** Giriş, kayıt, şifre kurtarma ve hesap silme POST uç noktalarında IP bazlı `FixedWindowRateLimiter` (dakikada 10 istek, `HTTP 429`).
- **Enjeksiyon & Tarayıcı Korumaları:** `%100` parametreli SQL sorguları + `ORDER BY` beyaz listesi, tüm POST formlarında `ValidateAntiForgeryToken` (CSRF), `Url.IsLocalUrl` (Open Redirect), e-posta şablonlarında `HtmlEncode`, Excel çıktısında formül enjeksiyonu temizliği, `Content-Security-Policy (CSP)`, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `HSTS` ve dinamik sayfalarda `Cache-Control: no-store`.

---

## Kurulum ve Çalıştırma

1. **Depoyu klonlayın:**
   ```bash
   git clone https://github.com/Ferenip/MuhasebeAsistanMVC.git
   cd MuhasebeAsistanMVC
   ```
2. **Veritabanını hazırlayın:**
   - SQL Server Management Studio (SSMS) üzerinde `Database/setup.sql` betiğini açıp çalıştırın (`F5`). Bu betik `MuhasebeAsistandb` veritabanını, tabloları, kısıtları, ortak kategorileri ve demo hesapları otomatik oluşturur.
   - `MuhasebeAsistanMVC/appsettings.json` içindeki `ConnectionStrings:DefaultConnection` değerini kendi SQL Server örneğinize göre güncelleyin.
   - Uygulama ilk açılışta `DatabaseInitializer` ile demo hesap şifrelerini otomatik olarak PBKDF2 ile hashler.
3. **(İsteğe bağlı) SMTP E-posta ayarlarını yapılandırın (User Secrets önerilir):**
   ```bash
   cd MuhasebeAsistanMVC
   dotnet user-secrets set "SmtpSettings:SenderEmail" "ornek@gmail.com"
   dotnet user-secrets set "SmtpSettings:AppPassword" "uygulama_sifreniz"
   ```
4. **Uygulamayı çalıştırın:**
   ```bash
   dotnet run
   ```

### Demo Giriş Bilgileri (Seed Verisi)
- **Yönetici (Admin):** `admin` / `Admin123!`
- **İşletme Kullanıcısı:** `ahmet` / `Ahmet123!`

