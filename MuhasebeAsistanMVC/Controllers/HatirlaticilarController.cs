using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.Services;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Borç ve ödeme hatırlatıcıları sayfalarının HTTP uç noktalarını yönetir.
    /// Tüm veri ve iş kuralları <see cref="IHatirlaticiService"/> ile <see cref="IBildirimService"/> üzerinden yürütülür.
    /// </summary>
    public class HatirlaticilarController : UserBaseController
    {
        private const string BasariMesajiAnahtari = "BasariMesaji";
        private const string HataMesajiAnahtari = "HataMesaji";

        private readonly IHatirlaticiService _hatirlaticiService;
        private readonly IBildirimService _bildirimService;

        public HatirlaticilarController(IHatirlaticiService hatirlaticiService, IBildirimService bildirimService)
        {
            _hatirlaticiService = hatirlaticiService;
            _bildirimService = bildirimService;
        }

        /// <summary>
        /// Ödeme hatırlatıcıları listesini ve özet kartlarını gösterir.
        /// Sayfa açıldığında vadesi yaklaşan ve henüz maili gönderilmemiş borçlar için otomatik e-posta bildirimi tetikler.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(string? arama, string? durum, string sirala = "vade_asc", int sayfa = 1)
        {
            int uid = OturumKullaniciId;

            // Liste çekilmeden önce mail kontrolü yapılır ki gönderilen kayıtların "Gönderildi" rozeti anında ekrana yansısın.
            var autoMail = await _bildirimService.YaklasanBorcMailleriniGonderAsync(uid);
            if (autoMail.GonderilenSayisi > 0)
            {
                TempData[BasariMesajiAnahtari] =
                    $"Vadesi yaklaşan {autoMail.GonderilenSayisi} ödeme için kayıtlı e-posta adresinize hatırlatma maili gönderildi.";
            }

            var vm = await _hatirlaticiService.ListeGetirAsync(uid, arama, durum, sirala, sayfa);
            return View(vm);
        }

        /// <summary>Yeni ödeme hatırlatıcısı ekleme formunu kullanıcının cari seçenekleriyle birlikte açar.</summary>
        [HttpGet]
        public async Task<IActionResult> Ekle()
        {
            var vm = await _hatirlaticiService.YeniFormHazirlaAsync(OturumKullaniciId);
            return View("Form", vm);
        }

        /// <summary>Yeni ödeme hatırlatıcısını doğrular ve kaydeder.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(HatirlaticiFormViewModel model)
        {
            int uid = OturumKullaniciId;

            // IDOR kontrolü ModelState öncesi yapılır; formda başka hata varsa cari hatası da aynı turda görünür.
            if (!await _hatirlaticiService.CariSecimiGecerliMiAsync(model.CariId, uid))
                ModelState.AddModelError(nameof(model.CariId), "Geçersiz cari hesap seçimi.");

            if (!ModelState.IsValid)
            {
                model.Cariler = await _hatirlaticiService.CariSecenekleriniGetirAsync(uid);
                return View("Form", model);
            }

            var (sonuc, hataAlani) = await _hatirlaticiService.EkleAsync(uid, model);
            if (!sonuc.Basarili && hataAlani is not null)
            {
                ModelState.AddModelError(hataAlani, sonuc.Mesaj);
                model.Cariler = await _hatirlaticiService.CariSecenekleriniGetirAsync(uid);
                return View("Form", model);
            }

            MesajKaydet(sonuc);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Seçilen hatırlatıcıyı düzenleme formunda açar; bulunamazsa veya başkasına aitse listeye yönlendirir.</summary>
        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var vm = await _hatirlaticiService.FormIcinGetirAsync(id, OturumKullaniciId);
            if (vm is null)
            {
                TempData[HataMesajiAnahtari] = "Hatırlatıcı bulunamadı veya erişim yetkiniz yok.";
                return RedirectToAction(nameof(Index));
            }

            return View("Form", vm);
        }

        /// <summary>Düzenlenen ödeme hatırlatıcısını doğrular ve günceller.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(HatirlaticiFormViewModel model)
        {
            int uid = OturumKullaniciId;

            if (!await _hatirlaticiService.CariSecimiGecerliMiAsync(model.CariId, uid))
                ModelState.AddModelError(nameof(model.CariId), "Geçersiz cari hesap seçimi.");

            if (!ModelState.IsValid)
            {
                model.Cariler = await _hatirlaticiService.CariSecenekleriniGetirAsync(uid);
                return View("Form", model);
            }

            var (sonuc, hataAlani) = await _hatirlaticiService.GuncelleAsync(uid, model);
            if (!sonuc.Basarili && hataAlani is not null)
            {
                ModelState.AddModelError(hataAlani, sonuc.Mesaj);
                model.Cariler = await _hatirlaticiService.CariSecenekleriniGetirAsync(uid);
                return View("Form", model);
            }

            MesajKaydet(sonuc);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Ödeme hatırlatıcısını ödendi olarak işaretler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OdendiIsaretle(int id)
        {
            var sonuc = await _hatirlaticiService.OdendiIsaretleAsync(id, OturumKullaniciId);
            MesajKaydet(sonuc);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Kullanıcının manuel tetiklemesiyle yaklaşan borçlar için e-posta gönderimini başlatır.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MailBildirimKontrolEt()
        {
            var sonuc = await _bildirimService.YaklasanBorcMailleriniGonderAsync(OturumKullaniciId);

            if (!string.IsNullOrEmpty(sonuc.HataMesaji))
                TempData[HataMesajiAnahtari] = sonuc.HataMesaji;
            else if (sonuc.GonderilenSayisi > 0)
                TempData[BasariMesajiAnahtari] = $"{sonuc.GonderilenSayisi} adet yaklaşan ödeme için e-posta hatırlatması gönderildi.";
            else
                TempData[BasariMesajiAnahtari] = "Mail gönderilmeyi bekleyen yeni bir yaklaşan ödeme bulunmuyor.";

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Ödeme hatırlatıcısını siler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var sonuc = await _hatirlaticiService.SilAsync(id, OturumKullaniciId);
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
