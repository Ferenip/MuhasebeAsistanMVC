using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Services;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Kullanıcı profili, kazanç performansı özeti ve profil içi doğrulamalı şifre değiştirme ekranlarının controller'ı.
    /// <see cref="UserBaseController"/> üzerinden yalnızca <c>Kullanici</c> rolüne açıktır; veri ve iş kuralları
    /// <see cref="IProfilService"/> katmanındadır.
    /// </summary>
    public class ProfilController : UserBaseController
    {
        private const string TempBasari = "BasariMesaji";
        private const string TempHata = "HataMesaji";
        private const string TempKodGonderildi = "KodGonderildi";

        private readonly IProfilService _profilService;

        public ProfilController(IProfilService profilService)
        {
            _profilService = profilService;
        }

        /// <summary>Profil özetini, kazanç kartlarını ve dönemsel performans grafiklerini gösterir.</summary>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var vm = await _profilService.ProfilSayfasiGetirAsync(OturumKullaniciId);
            if (vm == null) return RedirectToAction("Login", "Auth");
            return View(vm);
        }

        /// <summary>Kullanıcının ad-soyad, işletme, e-posta ve telefon bilgilerini günceller ve oturum çerezini yeniler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BilgileriGuncelle([Bind(Prefix = "Bilgi")] ProfilBilgiViewModel model)
        {
            int uid = OturumKullaniciId;
            if (!ModelState.IsValid)
                return await ProfilHataSayfasiAsync(uid, model);

            string kullaniciAdi = User.Identity!.Name!;
            string rolAdi = User.FindFirstValue(ClaimTypes.Role) ?? "Kullanici";

            var sonuc = await _profilService.BilgileriGuncelleAsync(uid, kullaniciAdi, rolAdi, model);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(sonuc.HataAlani ?? string.Empty, sonuc.Mesaj);
                return await ProfilHataSayfasiAsync(uid, model);
            }

            // Üst bardaki ad/işletme ve e-posta claim'lerinin hemen güncellenmesi için çerez yeniden yazılır
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, sonuc.YeniPrincipal!);

            TempData[TempBasari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Ayrı şifre değiştirme sayfasını açar.</summary>
        [HttpGet]
        public async Task<IActionResult> SifreDegistir()
        {
            var vm = await _profilService.SifreDegistirSayfasiGetirAsync(OturumKullaniciId);
            if (vm == null) return RedirectToAction("Login", "Auth");
            return View(vm);
        }

        /// <summary>Senaryo A - Adım 1: Oturumdaki kullanıcının kayıtlı e-postasına 6 haneli doğrulama kodu gönderir.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SifreKoduGonder()
        {
            var sonuc = await _profilService.SifreKoduGonderAsync(OturumKullaniciId);
            if (sonuc.Basarili)
            {
                TempData[TempBasari] = sonuc.Mesaj;
                TempData[TempKodGonderildi] = true;
            }
            else
            {
                TempData[TempHata] = sonuc.Mesaj;
            }

            return RedirectToAction(nameof(SifreDegistir));
        }

        /// <summary>Senaryo A - Adım 2: E-posta doğrulama kodunu onaylayıp yeni şifreyi kaydeder.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SifreDegistir([Bind(Prefix = "Sifre")] ProfilSifreDegistirViewModel model)
        {
            int uid = OturumKullaniciId;
            if (!ModelState.IsValid)
            {
                return View(new ProfilSifreSayfaViewModel
                {
                    MaskeliEposta = await _profilService.MaskeliEpostaGetirAsync(uid),
                    Sifre = model
                });
            }

            var sonuc = await _profilService.SifreDegistirAsync(uid, User.Identity!.Name!, model);
            if (!sonuc.Basarili)
            {
                if (sonuc.Hatalar != null)
                {
                    foreach (var hata in sonuc.Hatalar)
                        ModelState.AddModelError(hata.Alan, hata.Mesaj);
                }

                return View(new ProfilSifreSayfaViewModel
                {
                    MaskeliEposta = await _profilService.MaskeliEpostaGetirAsync(uid),
                    Sifre = model
                });
            }

            TempData[TempBasari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Hesabı kalıcı olarak silme onay ekranını açar.</summary>
        [HttpGet]
        public IActionResult HesabiSil()
        {
            return View(new ProfilHesapSilViewModel());
        }

        /// <summary>Mevcut şifreyi ve kullanıcı onayını doğrulayıp hesabı ve tüm verilerini kalıcı olarak siler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HesabiSil(ProfilHesapSilViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var (sonuc, hataAlani) = await _profilService.HesabiSilAsync(OturumKullaniciId, User.Identity!.Name!, model);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(hataAlani ?? string.Empty, sonuc.Mesaj);
                return View(model);
            }

            // Hesap silindiği için oturum çerezini anında temizle ve giriş ekranına yönlendir
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData[TempBasari] = sonuc.Mesaj;
            return RedirectToAction("Login", "Auth");
        }

        /// <summary>Profil formu hata verdiğinde grafik verilerini yeniden yükleyip düzenleme panelini açık döndürür.</summary>
        private async Task<IActionResult> ProfilHataSayfasiAsync(int kullaniciId, ProfilBilgiViewModel model)
        {
            var sayfaVm = await _profilService.ProfilSayfasiGetirAsync(kullaniciId);
            if (sayfaVm == null) return RedirectToAction("Login", "Auth");

            sayfaVm.Bilgi = model;
            sayfaVm.GuvenlikPaneliAcik = true;
            return View("Index", sayfaVm);
        }
    }
}
