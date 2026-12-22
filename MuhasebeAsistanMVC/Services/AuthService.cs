using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IAuthService"/> uygulaması.
    /// Giriş, kayıt ve şifre kurtarma adımlarındaki tüm iş kuralları ve güvenlik sertleştirmelerini yürütür.
    /// </summary>
    public class AuthService : IAuthService
    {
        private const string VarsayilanKullaniciRolu = "Kullanici";
        private const string KurtarmaAmaci = "SifreKurtarma";

        private readonly IKullaniciRepository _kullaniciRepo;
        private readonly ISifrePolitikasiService _sifreService;
        private readonly IDogrulamaKoduService _kodService;
        private readonly ISifreKurtarmaTokenService _tokenService;

        public AuthService(
            IKullaniciRepository kullaniciRepo,
            ISifrePolitikasiService sifreService,
            IDogrulamaKoduService kodService,
            ISifreKurtarmaTokenService tokenService)
        {
            _kullaniciRepo = kullaniciRepo;
            _sifreService = sifreService;
            _kodService = kodService;
            _tokenService = tokenService;
        }

        /// <inheritdoc />
        public async Task<GirisSonucu> GirisYapAsync(LoginViewModel model)
        {
            var kullanici = await _kullaniciRepo.GirisIcinBulAsync(model.KullaniciAdiVeyaEposta.Trim());
            if (kullanici == null)
                return new GirisSonucu(false, "Kullanıcı adı/e-posta veya şifre hatalı.");

            // Önce şifre doğrulanır; böylece yanlış şifreyle bir hesabın pasif olduğu bilgisi dışarı sızdırılmaz
            if (!_sifreService.SifreDogrula(kullanici.KullaniciAdi, kullanici.SifreHash, model.Sifre))
                return new GirisSonucu(false, "Kullanıcı adı/e-posta veya şifre hatalı.");

            if (!kullanici.AktifMi)
                return new GirisSonucu(false, "Hesabınız pasif durumdadır. Lütfen sistem yöneticisi ile iletişime geçin.");

            var principal = ClaimsPrincipalOlustur(
                kullanici.KullaniciId,
                kullanici.KullaniciAdi,
                kullanici.Eposta,
                kullanici.RolAdi,
                kullanici.AdSoyad,
                kullanici.IsletmeAdi);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.BeniHatirla,
                ExpiresUtc = model.BeniHatirla
                    ? DateTimeOffset.UtcNow.AddDays(7)
                    : DateTimeOffset.UtcNow.AddHours(2)
            };

            return new GirisSonucu(true, null, principal, authProperties, kullanici.RolAdi);
        }

        /// <inheritdoc />
        public async Task<KayitSonucu> KayitOlAsync(RegisterViewModel model)
        {
            // 1) Güncel standart şifre politikası kontrolü
            var sifreSonuc = _sifreService.SifreKontrolEt(model.Sifre);
            if (!sifreSonuc.GecerliMi)
            {
                var hatalar = sifreSonuc.Hatalar
                    .Select(hata => new AlanHatasi(nameof(model.Sifre), hata))
                    .ToList();
                return new KayitSonucu(false, null, hatalar);
            }

            string kullaniciAdi = model.KullaniciAdi.Trim();
            string eposta = model.Eposta.Trim().ToLowerInvariant();

            // 2) Tekrarlı kullanıcı adı kontrolü
            if (await _kullaniciRepo.KullaniciAdiVarMiAsync(kullaniciAdi))
            {
                return new KayitSonucu(false, null, new List<AlanHatasi>
                {
                    new(nameof(model.KullaniciAdi), "Bu kullanıcı adı zaten kayıtlı.")
                });
            }

            // 3) Tekrarlı e-posta kontrolü
            if (await _kullaniciRepo.EpostaVarMiAsync(eposta))
            {
                return new KayitSonucu(false, null, new List<AlanHatasi>
                {
                    new(nameof(model.Eposta), "Bu e-posta adresi zaten kayıtlı.")
                });
            }

            // 4) Normal kullanıcı RolId'sini al
            int? rolId = await _kullaniciRepo.RolIdGetirAsync(VarsayilanKullaniciRolu);
            if (!rolId.HasValue)
            {
                return new KayitSonucu(false, null, new List<AlanHatasi>
                {
                    new(string.Empty, "Sistem rol tanımı bulunamadı.")
                });
            }

            // 5) Şifreyi PBKDF2 + Salt ile hash'le ve kullanıcıyı kaydet
            string hash = _sifreService.HashOlustur(kullaniciAdi, model.Sifre);

            await _kullaniciRepo.EkleAsync(new YeniKullaniciKaydi(
                RolId: rolId.Value,
                AdSoyad: model.AdSoyad.Trim(),
                IsletmeAdi: model.IsletmeAdi.Trim(),
                KullaniciAdi: kullaniciAdi,
                Eposta: eposta,
                Telefon: model.Telefon.Trim(),
                SifreHash: hash));

            return new KayitSonucu(true, "Kayıt işleminiz başarıyla tamamlandı. Şimdi giriş yapabilirsiniz.");
        }

        /// <inheritdoc />
        public async Task<SifreKurtarmaTalepSonucu> SifreKurtarmaBaslatAsync(SifremiUnuttumTalepViewModel model)
        {
            var kullanici = await _kullaniciRepo.KurtarmaIcinBulAsync(
                model.KullaniciAdi.Trim(),
                model.Eposta.Trim().ToLowerInvariant());

            if (kullanici == null)
                return new SifreKurtarmaTalepSonucu(false, "Girilen kullanıcı adı ve e-posta adresi ile eşleşen bir hesap bulunamadı.");

            if (!kullanici.AktifMi)
                return new SifreKurtarmaTalepSonucu(false, "Bu hesap pasif durumdadır. Şifre kurtarma işlemi yapılamaz.");

            var kodSonuc = await _kodService.KodOlusturVeGonderAsync(
                kullanici.KullaniciId,
                kullanici.Eposta,
                kullanici.AdSoyad,
                KurtarmaAmaci);

            if (!kodSonuc.Basarili)
                return new SifreKurtarmaTalepSonucu(false, kodSonuc.Mesaj);

            // KullaniciId dışarıdan değiştirilemeyecek şekilde imzalı token ile TempData üzerinden taşınır
            string token = _tokenService.KodTokenUret(kullanici.KullaniciId);
            return new SifreKurtarmaTalepSonucu(true, kodSonuc.Mesaj, token);
        }

        /// <inheritdoc />
        public bool KodTokenGecerliMi(string? token)
            => _tokenService.KodTokenCoz(token, out _);

        /// <inheritdoc />
        public async Task<KurtarmaKodDogrulamaSonucu> KurtarmaKoduDogrulaAsync(string? token, string kod)
        {
            if (!_tokenService.KodTokenCoz(token, out int kullaniciId))
                return new KurtarmaKodDogrulamaSonucu(false, true, "İşlem süresi dolmuş. Lütfen yeniden doğrulama kodu isteyin.");

            var dogrulama = await _kodService.KoduDogrulaVeTuketAsync(kullaniciId, kod, KurtarmaAmaci);
            if (!dogrulama.Gecerli)
                return new KurtarmaKodDogrulamaSonucu(false, false, dogrulama.Mesaj);

            // Kod onaylandı -> yeni şifre adımı için şifre hash parmak izine bağlı tek kullanımlık onay token'ı üret
            string onayToken = await _tokenService.OnayTokenUretAsync(kullaniciId);
            return new KurtarmaKodDogrulamaSonucu(
                true,
                false,
                "Doğrulama kodu onaylandı. Şimdi yeni şifrenizi belirleyebilirsiniz.",
                onayToken);
        }

        /// <inheritdoc />
        public async Task<bool> OnayTokenGecerliMiAsync(string? onayToken)
            => await _tokenService.OnayTokenCozAsync(onayToken) != null;

        /// <inheritdoc />
        public async Task<YeniSifreBelirleSonucu> YeniSifreBelirleAsync(YeniSifreBelirleViewModel model)
        {
            int? cozulenId = await _tokenService.OnayTokenCozAsync(model.OnayToken);
            if (cozulenId == null)
            {
                return new YeniSifreBelirleSonucu(
                    YeniSifreDurum.TokenGecersiz,
                    "Şifre değiştirme yetki süresi dolmuş veya daha önce kullanılmış. Lütfen işlemi yeniden başlatın.");
            }

            var sifreSonuc = _sifreService.SifreKontrolEt(model.YeniSifre);
            if (!sifreSonuc.GecerliMi)
                return new YeniSifreBelirleSonucu(YeniSifreDurum.SifrePolitikasiHatasi, null, sifreSonuc.Hatalar);

            string? kullaniciAdi = await _kullaniciRepo.KullaniciAdiGetirAsync(cozulenId.Value);
            if (kullaniciAdi == null)
                return new YeniSifreBelirleSonucu(YeniSifreDurum.KullaniciBulunamadi, "Kullanıcı bulunamadı.");

            // Şifre güncellendiği anda veritabanındaki hash değişir; mevcut onay token'ı da otomatik olarak geçersiz kalır
            string yeniHash = _sifreService.HashOlustur(kullaniciAdi, model.YeniSifre);
            await _kullaniciRepo.SifreHashGuncelleAsync(cozulenId.Value, yeniHash);

            return new YeniSifreBelirleSonucu(
                YeniSifreDurum.Basarili,
                "Şifreniz başarıyla güncellendi. Yeni şifrenizle giriş yapabilirsiniz.");
        }

        /// <inheritdoc />
        public ClaimsPrincipal ClaimsPrincipalOlustur(
            int kullaniciId,
            string kullaniciAdi,
            string eposta,
            string rolAdi,
            string adSoyad,
            string isletmeAdi)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, kullaniciId.ToString()),
                new(ClaimTypes.Name, kullaniciAdi),
                new(ClaimTypes.Email, eposta),
                new(ClaimTypes.Role, rolAdi),
                new("AdSoyad", adSoyad),
                new("IsletmeAdi", isletmeAdi)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }
    }
}
