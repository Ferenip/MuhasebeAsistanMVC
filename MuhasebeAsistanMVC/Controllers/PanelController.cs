using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Services;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Kullanıcının ana kontrol panelini (Dashboard) ve güvenli Excel rapor indirme uç noktasını yönetir.
    /// Tüm veri hazırlama işleri <see cref="IPanelService"/> ve <see cref="IExcelRaporService"/> servislerindedir.
    /// </summary>
    public class PanelController : UserBaseController
    {
        private const string ExcelMimeTuru = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        private readonly IPanelService _panelService;
        private readonly IExcelRaporService _excelRaporService;

        public PanelController(IPanelService panelService, IExcelRaporService excelRaporService)
        {
            _panelService = panelService;
            _excelRaporService = excelRaporService;
        }

        /// <summary>Bu ay özeti, 6 aylık gelir/gider grafiği, son işlemler ve yaklaşan borçlarla ana paneli gösterir.</summary>
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var vm = await _panelService.DashboardGetirAsync(OturumKullaniciId);
            return View(vm);
        }

        /// <summary>
        /// Kullanıcının tüm mali verilerini makrosuz ve formül enjeksiyonuna karşı temizlenmiş <c>.xlsx</c> dosyası
        /// olarak bellekte üretip indirir (POST + AntiForgery korumalı).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExcelRaporIndir()
        {
            string isletmeAdi = User.FindFirst("IsletmeAdi")?.Value ?? "Isletme";
            byte[] dosyaBytes = await _excelRaporService.KullaniciFinansRaporuOlusturAsync(OturumKullaniciId, isletmeAdi);
            string dosyaAdi = $"MaliRapor_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

            return File(dosyaBytes, ExcelMimeTuru, dosyaAdi);
        }
    }
}
