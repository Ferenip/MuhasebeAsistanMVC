using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Services;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Yönetim (Admin) panelinin HTTP giriş noktası: sistem dashboard'u, işletme kullanıcı yönetimi ve
    /// ortak kategori yönetimi ekranlarını sunar.
    /// Yalnızca <c>Admin</c> rolüne açıktır; bu yüzden işletme kullanıcılarına özel <see cref="UserBaseController"/>'dan
    /// türemez. Tüm iş kuralları ve veri erişimi <see cref="IAdminService"/> üzerinden yürütülür.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private const string BasariMesajiAnahtari = "BasariMesaji";
        private const string HataMesajiAnahtari = "HataMesaji";

        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        /// <summary>Oturumdaki yöneticinin kimlik bilgisinden okunan <c>KullaniciId</c> değeri.</summary>
        private int OturumAdminId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ==================== SİSTEM DASHBOARD ====================

        /// <summary>Anonim sistem metrikleri, 6 aylık kayıt grafiği ve son kayıtları gösterir.</summary>
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var vm = await _adminService.DashboardGetirAsync();
            return View(vm);
        }

        // ==================== KULLANICI YÖNETİMİ ====================

        /// <summary>Filtrelenmiş, sıralanmış ve sayfalanmış kullanıcı listesini gösterir.</summary>
        [HttpGet]
        public async Task<IActionResult> Kullanicilar(
            string? arama, string? durum, string? rol,
            string sirala = "yeni", int sayfa = 1)
        {
            var vm = await _adminService.KullanicilariGetirAsync(arama, durum, rol, sirala, sayfa);
            return View(vm);
        }

        /// <summary>Seçilen kullanıcının aktif/pasif durumunu değiştirir.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KullaniciDurumDegistir(int id)
        {
            var sonuc = await _adminService.KullaniciDurumDegistirAsync(id, OturumAdminId);
            TempData[sonuc.Basarili ? BasariMesajiAnahtari : HataMesajiAnahtari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Kullanicilar));
        }

        /// <summary>Seçilen kullanıcının bilgi, rol ve durum düzenleme formunu açar.</summary>
        [HttpGet]
        public async Task<IActionResult> KullaniciDuzenle(int id)
        {
            var vm = await _adminService.KullaniciGetirAsync(id, OturumAdminId);
            if (vm is null)
            {
                TempData[HataMesajiAnahtari] = "Kullanıcı bulunamadı.";
                return RedirectToAction(nameof(Kullanicilar));
            }

            return View("KullaniciForm", vm);
        }

        /// <summary>Düzenlenen kullanıcı bilgilerini ve rol/durum değişikliklerini doğrular ve kaydeder.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KullaniciDuzenle(AdminKullaniciFormViewModel model)
        {
            model.KendiHesabiMi = model.KullaniciId == OturumAdminId;

            if (!ModelState.IsValid)
            {
                model.Roller = await _adminService.RolSecenekleriniGetirAsync();
                return View("KullaniciForm", model);
            }

            var (sonuc, hataAlani) = await _adminService.KullaniciGuncelleAsync(model, OturumAdminId);
            if (!sonuc.Basarili && hataAlani is not null)
            {
                ModelState.AddModelError(hataAlani, sonuc.Mesaj);
                model.Roller = await _adminService.RolSecenekleriniGetirAsync();
                return View("KullaniciForm", model);
            }

            TempData[sonuc.Basarili ? BasariMesajiAnahtari : HataMesajiAnahtari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Kullanicilar));
        }

        /// <summary>Seçilen kullanıcıyı ve bağlı tüm kayıtlarını kalıcı olarak siler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KullaniciSil(int id)
        {
            var sonuc = await _adminService.KullaniciSilAsync(id, OturumAdminId);
            TempData[sonuc.Basarili ? BasariMesajiAnahtari : HataMesajiAnahtari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Kullanicilar));
        }

        // ==================== ORTAK KATEGORİLER YÖNETİMİ ====================

        /// <summary>Filtrelenmiş ve sayfalanmış ortak kategori listesini gösterir.</summary>
        [HttpGet]
        public async Task<IActionResult> Kategoriler(string? arama, string? tur, string? durum, int sayfa = 1)
        {
            var vm = await _adminService.KategorileriGetirAsync(arama, tur, durum, sayfa);
            return View(vm);
        }

        /// <summary>Yeni ortak kategori oluşturma formunu açar.</summary>
        [HttpGet]
        public IActionResult KategoriEkle()
        {
            return View("KategoriForm", new AdminKategoriFormViewModel());
        }

        /// <summary>Yeni ortak kategori kaydını doğrular ve oluşturur.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KategoriEkle(AdminKategoriFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View("KategoriForm", model);

            var (sonuc, hataAlani) = await _adminService.KategoriEkleAsync(model);
            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(hataAlani ?? string.Empty, sonuc.Mesaj);
                return View("KategoriForm", model);
            }

            TempData[BasariMesajiAnahtari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Kategoriler));
        }

        /// <summary>Mevcut ortak kategorinin düzenleme formunu açar.</summary>
        [HttpGet]
        public async Task<IActionResult> KategoriDuzenle(int id)
        {
            var vm = await _adminService.KategoriGetirAsync(id);
            if (vm is null)
            {
                TempData[HataMesajiAnahtari] = "Kategori bulunamadı.";
                return RedirectToAction(nameof(Kategoriler));
            }

            return View("KategoriForm", vm);
        }

        /// <summary>Ortak kategori değişikliklerini doğrular ve kaydeder.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KategoriDuzenle(AdminKategoriFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View("KategoriForm", model);

            var (sonuc, hataAlani) = await _adminService.KategoriGuncelleAsync(model);
            if (!sonuc.Basarili && hataAlani is not null)
            {
                // Alan bazlı iş kuralı hatası (geçersiz tür veya ad çakışması): kullanıcıyı formda tut.
                ModelState.AddModelError(hataAlani, sonuc.Mesaj);
                return View("KategoriForm", model);
            }

            TempData[sonuc.Basarili ? BasariMesajiAnahtari : HataMesajiAnahtari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Kategoriler));
        }

        /// <summary>Seçilen ortak kategorinin aktif/pasif durumunu değiştirir.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KategoriDurumDegistir(int id)
        {
            var sonuc = await _adminService.KategoriDurumDegistirAsync(id);
            TempData[sonuc.Basarili ? BasariMesajiAnahtari : HataMesajiAnahtari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Kategoriler));
        }

        /// <summary>Kullanımda olmayan ortak kategoriyi siler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KategoriSil(int id)
        {
            var sonuc = await _adminService.KategoriSilAsync(id);
            TempData[sonuc.Basarili ? BasariMesajiAnahtari : HataMesajiAnahtari] = sonuc.Mesaj;
            return RedirectToAction(nameof(Kategoriler));
        }
    }
}
