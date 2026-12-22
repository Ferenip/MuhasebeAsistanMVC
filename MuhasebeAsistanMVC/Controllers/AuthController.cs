using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Services;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Giriş, kayıt, çıkış, yetkisiz erişim ve 3 adımlı şifre kurtarma ekranlarını yöneten ince HTTP controller'ı.
    /// İş kuralları ve veri erişimi <see cref="IAuthService"/> katmanındadır; bu sınıf yalnızca HTTP akışı,
    /// <c>TempData</c> token/mesaj yönetimi ve oturum çerezi (<c>SignInAsync</c>/<c>SignOutAsync</c>) ile ilgilenir.
    /// </summary>
    public class AuthController : Controller
    {
        private const string TempKodToken = "KodToken";
        private const string TempOnayToken = "OnayToken";
        private const string TempBasari = "BasariMesaji";
        private const string TempHata = "HataMesaji";
        private const string TempBilgi = "BilgiMesaji";

        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        // ==================== GİRİŞ (LOGIN) ====================

        /// <summary>Giriş sayfasını açar; kullanıcı zaten oturum açmışsa rolüne uygun panele yönlendirir.</summary>
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return User.IsInRole("Admin")
                    ? RedirectToAction("Dashboard", "Admin")
                    : RedirectToAction("Dashboard", "Panel");
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        /// <summary>Kimlik bilgilerini doğrular ve geçerliyse oturum çerezini oluşturur.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid)
                return View(model);

            var sonuc = await _authService.GirisYapAsync(model);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.HataMesaji!);
                return View(model);
            }

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                sonuc.Principal!,
                sonuc.AuthProperties);

            // Open Redirect saldırısına karşı yalnızca uygulama içi yerel adreslere yönlendirilir
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return sonuc.RolAdi == "Admin"
                ? RedirectToAction("Dashboard", "Admin")
                : RedirectToAction("Dashboard", "Panel");
        }

        // ==================== KAYIT (REGISTER) ====================

        /// <summary>Yeni kullanıcı kayıt formunu açar.</summary>
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Login");

            return View();
        }

        /// <summary>Yeni kullanıcı kaydını iş kurallarıyla doğrulayıp oluşturur.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var sonuc = await _authService.KayitOlAsync(model);
            if (!sonuc.Basarili)
            {
                if (sonuc.Hatalar != null)
                {
                    foreach (var hata in sonuc.Hatalar)
                        ModelState.AddModelError(hata.Alan, hata.Mesaj);
                }
                return View(model);
            }

            TempData[TempBasari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Login));
        }

        // ==================== ŞİFRE KURTARMA (SENARYO B - ADIM 1) ====================

        /// <summary>Şifre kurtarma talep ekranını açar.</summary>
        [HttpGet]
        public IActionResult SifremiUnuttum()
        {
            return View();
        }

        /// <summary>Kullanıcı adı ve e-postayı eşleştirip tek kullanımlık doğrulama kodu gönderir.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SifremiUnuttum(SifremiUnuttumTalepViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var sonuc = await _authService.SifreKurtarmaBaslatAsync(model);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                return View(model);
            }

            // Token URL'de değil TempData (şifreli çerez) üzerinden taşınır; tarayıcı geçmişine ve sunucu loglarına düşmez
            TempData[TempKodToken] = sonuc.KodToken;
            TempData[TempBilgi] = sonuc.Mesaj;
            return RedirectToAction(nameof(KodDogrula));
        }

        // ==================== ŞİFRE KURTARMA (SENARYO B - ADIM 2: KOD DOĞRULA) ====================

        /// <summary>E-postaya gönderilen 6 haneli kodun girileceği ekranı açar.</summary>
        [HttpGet]
        public IActionResult KodDogrula()
        {
            // Sayfa yenilenirse token kaybolmasın diye Peek + Keep kullanılır
            string? token = TempData.Peek(TempKodToken) as string;
            if (!_authService.KodTokenGecerliMi(token))
            {
                TempData[TempHata] = "Şifre kurtarma oturumunuz geçersiz veya süresi dolmuş. Lütfen tekrar başlayın.";
                return RedirectToAction(nameof(SifremiUnuttum));
            }

            TempData.Keep(TempKodToken);
            TempData.Keep(TempBilgi);
            return View(new KodDogrulaViewModel { Token = token! });
        }

        /// <summary>Girilen doğrulama kodunu denetler; geçerliyse tek kullanımlık onay token'ı ile yeni şifre adımına geçirir.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KodDogrula(KodDogrulaViewModel model)
        {
            // Önce token süresi kontrol edilir; süresi dolmuş formda alan doğrulaması göstermek yerine akış başa alınır
            if (!_authService.KodTokenGecerliMi(model.Token))
            {
                TempData[TempHata] = "İşlem süresi dolmuş. Lütfen yeniden doğrulama kodu isteyin.";
                return RedirectToAction(nameof(SifremiUnuttum));
            }

            if (!ModelState.IsValid)
                return View(model);

            var sonuc = await _authService.KurtarmaKoduDogrulaAsync(model.Token, model.Kod);
            if (sonuc.TokenGecersiz)
            {
                TempData[TempHata] = sonuc.Mesaj;
                return RedirectToAction(nameof(SifremiUnuttum));
            }

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(nameof(model.Kod), sonuc.Mesaj);
                return View(model);
            }

            TempData.Remove(TempKodToken);
            TempData[TempOnayToken] = sonuc.OnayToken;
            TempData[TempBasari] = sonuc.Mesaj;
            return RedirectToAction(nameof(YeniSifreBelirle));
        }

        // ==================== ŞİFRE KURTARMA (SENARYO B - ADIM 3: YENİ ŞİFRE) ====================

        /// <summary>Onay token'ını doğrulayarak yeni şifre belirleme ekranını açar.</summary>
        [HttpGet]
        public async Task<IActionResult> YeniSifreBelirle()
        {
            string? onayToken = TempData.Peek(TempOnayToken) as string;
            if (!await _authService.OnayTokenGecerliMiAsync(onayToken))
            {
                TempData[TempHata] = "Şifre değiştirme yetki süresi dolmuş. Lütfen işlemi yeniden başlatın.";
                return RedirectToAction(nameof(SifremiUnuttum));
            }

            TempData.Keep(TempOnayToken);
            TempData.Keep(TempBasari);
            return View(new YeniSifreBelirleViewModel { OnayToken = onayToken! });
        }

        /// <summary>Tek kullanımlık onay token'ıyla yeni şifreyi kaydeder ve kullanıcıyı giriş ekranına yönlendirir.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> YeniSifreBelirle(YeniSifreBelirleViewModel model)
        {
            // Süresi dolmuş ya da daha önce kullanılmış onay token'ı alan doğrulamasından önce reddedilir
            if (!await _authService.OnayTokenGecerliMiAsync(model.OnayToken))
            {
                TempData[TempHata] = "Şifre değiştirme yetki süresi dolmuş veya daha önce kullanılmış. Lütfen işlemi yeniden başlatın.";
                return RedirectToAction(nameof(SifremiUnuttum));
            }

            if (!ModelState.IsValid)
                return View(model);

            var sonuc = await _authService.YeniSifreBelirleAsync(model);
            switch (sonuc.Durum)
            {
                case YeniSifreDurum.TokenGecersiz:
                    TempData[TempHata] = sonuc.Mesaj;
                    return RedirectToAction(nameof(SifremiUnuttum));

                case YeniSifreDurum.SifrePolitikasiHatasi:
                    if (sonuc.SifreHatalari != null)
                    {
                        foreach (var hata in sonuc.SifreHatalari)
                            ModelState.AddModelError(nameof(model.YeniSifre), hata);
                    }
                    return View(model);

                case YeniSifreDurum.KullaniciBulunamadi:
                    TempData[TempHata] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Login));

                default:
                    TempData.Remove(TempOnayToken);
                    TempData[TempBasari] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Login));
            }
        }

        // ==================== ÇIKIŞ (LOGOUT) & YETKİSİZ ERİŞİM ====================

        /// <summary>Kullanıcının oturum çerezini siler ve giriş ekranına yönlendirir.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData[TempBasari] = "Güvenli şekilde çıkış yaptınız.";
            return RedirectToAction(nameof(Login));
        }

        /// <summary>Yetkisiz erişim (403) bilgilendirme sayfasını gösterir.</summary>
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
