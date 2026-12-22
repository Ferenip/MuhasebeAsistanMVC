using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.Services;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Müşteri ve tedarikçi (cari hesap) sayfalarının HTTP uç noktalarını yönetir.
    /// İş kuralları ve veritabanı erişimi <see cref="ICariService"/> katmanına devredilmiştir;
    /// controller yalnızca model doğrulama, <c>TempData</c> mesajı ve yönlendirme ile ilgilenir.
    /// </summary>
    public class CarilerController : UserBaseController
    {
        private const string BasariMesajiAnahtari = "BasariMesaji";
        private const string HataMesajiAnahtari = "HataMesaji";

        private readonly ICariService _cariService;

        public CarilerController(ICariService cariService)
        {
            _cariService = cariService;
        }

        /// <summary>Kullanıcının cari hesaplarını arama, tür filtresi, sıralama ve sayfalama seçenekleriyle listeler.</summary>
        [HttpGet]
        public async Task<IActionResult> Index(string? arama, string? tur, string sirala = "ad_asc", int sayfa = 1)
        {
            var vm = await _cariService.ListeGetirAsync(OturumKullaniciId, arama, tur, sirala, sayfa);
            return View(vm);
        }

        /// <summary>Yeni cari hesap ekleme formunu açar.</summary>
        [HttpGet]
        public IActionResult Ekle()
        {
            return View("Form", new CariFormViewModel());
        }

        /// <summary>Yeni cari hesap kaydını doğrular ve kaydeder.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(CariFormViewModel model)
        {
            // Diğer alanlarda da doğrulama hatası varsa tür hatası aynı anda kullanıcıya gösterilebilsin diye
            // ModelState kontrolünden önce tür beyaz listesi denetlenir.
            if (!_cariService.TurGecerliMi(model.CariTuru))
                ModelState.AddModelError(nameof(model.CariTuru), "Geçersiz cari türü.");

            if (!ModelState.IsValid)
                return View("Form", model);

            var (sonuc, hataAlani) = await _cariService.EkleAsync(OturumKullaniciId, model);
            if (!sonuc.Basarili && hataAlani is not null)
            {
                ModelState.AddModelError(hataAlani, sonuc.Mesaj);
                return View("Form", model);
            }

            MesajKaydet(sonuc);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Seçilen cari hesabı düzenleme formunda açar; kayıt yoksa veya başkasına aitse listeye döner.</summary>
        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var model = await _cariService.FormIcinGetirAsync(id, OturumKullaniciId);
            if (model is null)
            {
                TempData[HataMesajiAnahtari] = "Cari hesap bulunamadı veya erişim yetkiniz yok.";
                return RedirectToAction(nameof(Index));
            }

            return View("Form", model);
        }

        /// <summary>Düzenlenen cari hesap bilgilerini doğrular ve günceller.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(CariFormViewModel model)
        {
            if (!_cariService.TurGecerliMi(model.CariTuru))
                ModelState.AddModelError(nameof(model.CariTuru), "Geçersiz cari türü.");

            if (!ModelState.IsValid)
                return View("Form", model);

            var (sonuc, hataAlani) = await _cariService.GuncelleAsync(OturumKullaniciId, model);
            if (!sonuc.Basarili && hataAlani is not null)
            {
                ModelState.AddModelError(hataAlani, sonuc.Mesaj);
                return View("Form", model);
            }

            MesajKaydet(sonuc);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Bağlı mali hareketi veya ödeme hatırlatıcısı olmayan cari hesabı siler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var sonuc = await _cariService.SilAsync(id, OturumKullaniciId);
            MesajKaydet(sonuc);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Servis sonucunu kullanıcıya bir sonraki istekte gösterilmek üzere uygun <c>TempData</c> anahtarına yazar.</summary>
        private void MesajKaydet(IslemSonucu sonuc)
        {
            TempData[sonuc.Basarili ? BasariMesajiAnahtari : HataMesajiAnahtari] = sonuc.Mesaj;
        }
    }
}
