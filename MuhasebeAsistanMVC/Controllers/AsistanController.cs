using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Services;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Yerel Finans Asistanı ekranının HTTP uç noktaları: sohbet listesi, soru sorma,
    /// mesaj/sohbet silme ve tüm geçmişi temizleme.
    /// Yalnızca HTTP akışını ve temel giriş uzunluk doğrulamasını yönetir; analiz ve kalıcılık
    /// <see cref="IFinansAsistaniService"/> katmanındadır.
    /// </summary>
    public class AsistanController : UserBaseController
    {
        private const string BasariMesajiKey = "BasariMesaji";
        private const string HataMesajiKey = "HataMesaji";
        private const int MinSoruUzunlugu = 2;
        private const int MaxSoruUzunlugu = 500;

        private readonly IFinansAsistaniService _asistanService;

        public AsistanController(IFinansAsistaniService asistanService)
        {
            _asistanService = asistanService;
        }

        /// <summary>
        /// Asistan ana ekranını açar. Geçerli ve kullanıcıya ait bir <paramref name="sohbetId"/> verilmişse
        /// o sohbetin mesajlarını da yükler; aksi halde "Yeni Sohbet" ekranı gösterilir.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(int? sohbetId = null)
        {
            int uid = OturumKullaniciId;
            var vm = new AsistanSayfaViewModel
            {
                Sohbetler = await _asistanService.SohbetleriGetirAsync(uid)
            };

            if (sohbetId.HasValue && sohbetId.Value > 0)
            {
                // Başlık sorgusu aynı zamanda sahiplik kontrolüdür; başkasının sohbeti açılmaz.
                var baslik = await _asistanService.SohbetBasliginiGetirAsync(uid, sohbetId.Value);
                if (baslik != null)
                {
                    vm.AktifSohbetId = sohbetId.Value;
                    vm.AktifSohbetBaslik = baslik;
                    vm.Mesajlar = await _asistanService.SohbetMesajlariniGetirAsync(uid, sohbetId.Value);
                }
            }

            return View(vm);
        }

        /// <summary>
        /// Kullanıcının sorusunu uzunluk kurallarına göre doğrular, asistandan cevabı alıp kaydeder
        /// ve ilgili sohbet ekranına yönlendirir.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sor(int? sohbetId, string? yeniSoru)
        {
            if (string.IsNullOrWhiteSpace(yeniSoru) || yeniSoru.Trim().Length < MinSoruUzunlugu)
            {
                TempData[HataMesajiKey] = "Lütfen en az 2 karakterlik bir soru yazın.";
                return RedirectToAction(nameof(Index), new { sohbetId });
            }

            if (yeniSoru.Trim().Length > MaxSoruUzunlugu)
            {
                TempData[HataMesajiKey] = "Soru en fazla 500 karakter olabilir.";
                return RedirectToAction(nameof(Index), new { sohbetId });
            }

            int aktifSohbetId = await _asistanService.SoruSorVeKaydetAsync(OturumKullaniciId, sohbetId, yeniSoru);
            return RedirectToAction(nameof(Index), new { sohbetId = aktifSohbetId });
        }

        /// <summary>Sohbet içindeki tek bir soru-cevap kaydını siler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id, int? sohbetId)
        {
            bool silindi = await _asistanService.MesajSilAsync(id, OturumKullaniciId);
            TempData[silindi ? BasariMesajiKey : HataMesajiKey] =
                silindi ? "Mesaj silindi." : "Kayıt bulunamadı veya yetkiniz yok.";
            return RedirectToAction(nameof(Index), new { sohbetId });
        }

        /// <summary>Bir sohbeti tüm mesajlarıyla birlikte geçmişten kaldırır.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SohbetSil(int id, int? aktifSohbetId)
        {
            bool silindi = await _asistanService.SohbetSilAsync(id, OturumKullaniciId);
            TempData[silindi ? BasariMesajiKey : HataMesajiKey] =
                silindi ? "Sohbet geçmişten kaldırıldı." : "Sohbet bulunamadı veya yetkiniz yok.";

            // Silinen sohbet şu an açıksa Yeni Sohbet ekranına dön
            if (aktifSohbetId == id)
                return RedirectToAction(nameof(Index));

            return RedirectToAction(nameof(Index), new { sohbetId = aktifSohbetId });
        }

        /// <summary>Oturumdaki kullanıcının tüm sohbet geçmişini kalıcı olarak temizler.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GecmisiTemizle()
        {
            await _asistanService.GecmisiTemizleAsync(OturumKullaniciId);
            TempData[BasariMesajiKey] = "Tüm sohbet geçmişiniz temizlendi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
