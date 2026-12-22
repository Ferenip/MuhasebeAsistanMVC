using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Services;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Kullanıcının gelir ve gider hareketlerini listeleme, ekleme, düzenleme ve silme ekranlarını yönetir.
    /// Yalnızca HTTP akışıyla (model bağlama, ModelState, TempData ve yönlendirme) ilgilenir;
    /// iş kuralları ve veri erişimi <see cref="IIslemService"/> altındadır.
    /// </summary>
    public class IslemlerController : UserBaseController
    {
        private const string BasariMesajiKey = "BasariMesaji";
        private const string HataMesajiKey = "HataMesaji";

        private readonly IIslemService _islemService;

        public IslemlerController(IIslemService islemService)
        {
            _islemService = islemService;
        }

        /// <summary>Filtrelenmiş ve sayfalanmış mali hareket listesini gösterir.</summary>
        [HttpGet]
        public async Task<IActionResult> Index(
            string? arama,
            string? tur,
            int? kategoriId,
            DateTime? baslangicTarihi,
            DateTime? bitisTarihi,
            string sirala = "tarih_desc",
            int sayfa = 1)
        {
            var vm = await _islemService.ListeGetirAsync(
                OturumKullaniciId, arama, tur, kategoriId, baslangicTarihi, bitisTarihi, sirala, sayfa);

            return View(vm);
        }

        /// <summary>Yeni mali hareket ekleme formunu açar.</summary>
        [HttpGet]
        public async Task<IActionResult> Ekle()
        {
            var vm = await _islemService.YeniFormGetirAsync(OturumKullaniciId);
            return View("Form", vm);
        }

        /// <summary>Formdan gelen yeni mali hareketi doğrular ve kaydeder.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(IslemFormViewModel model)
        {
            // Alan kurallarına (DataAnnotations) ek olarak veritabanı bağımlı iş kurallarını da ModelState'e aktar.
            await IsKurallariniDogrulaAsync(model);

            if (!ModelState.IsValid)
            {
                await _islemService.FormSecenekleriniDoldurAsync(model, OturumKullaniciId);
                return View("Form", model);
            }

            var sonuc = await _islemService.EkleAsync(OturumKullaniciId, model);
            TempData[sonuc.Basarili ? BasariMesajiKey : HataMesajiKey] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Seçilen mali hareketin düzenleme formunu açar; kayıt kullanıcıya ait değilse listeye yönlendirir.</summary>
        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var vm = await _islemService.DuzenlemeFormuGetirAsync(id, OturumKullaniciId);
            if (vm == null)
            {
                TempData[HataMesajiKey] = "Kayıt bulunamadı veya erişim yetkiniz yok.";
                return RedirectToAction(nameof(Index));
            }

            return View("Form", vm);
        }

        /// <summary>Düzenlenen mali hareketi doğrular ve veritabanında günceller.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(IslemFormViewModel model)
        {
            await IsKurallariniDogrulaAsync(model);

            if (!ModelState.IsValid)
            {
                await _islemService.FormSecenekleriniDoldurAsync(model, OturumKullaniciId);
                return View("Form", model);
            }

            var sonuc = await _islemService.GuncelleAsync(OturumKullaniciId, model);
            TempData[sonuc.Basarili ? BasariMesajiKey : HataMesajiKey] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Kullanıcıya ait mali hareketi siler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var sonuc = await _islemService.SilAsync(id, OturumKullaniciId);
            TempData[sonuc.Basarili ? BasariMesajiKey : HataMesajiKey] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Servis katmanının döndürdüğü iş kuralı hatalarını ilgili form alanlarına ekler.</summary>
        private async Task IsKurallariniDogrulaAsync(IslemFormViewModel model)
        {
            var hatalar = await _islemService.FormuDogrulaAsync(OturumKullaniciId, model);
            foreach (var (alan, hata) in hatalar)
                ModelState.AddModelError(alan, hata);
        }
    }
}
