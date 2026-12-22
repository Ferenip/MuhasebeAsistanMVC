using System.Globalization;
using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IPanelService"/> uygulaması.
    /// Dashboard ekranındaki kartları, son 6 aylık Chart.js serilerini ve listeleri doldurur.
    /// </summary>
    public class PanelService : IPanelService
    {
        private static readonly CultureInfo TurkceKultur = new("tr-TR");

        private readonly IPanelRepository _panelRepository;

        public PanelService(IPanelRepository panelRepository)
        {
            _panelRepository = panelRepository;
        }

        /// <inheritdoc />
        public async Task<DashboardViewModel> DashboardGetirAsync(int kullaniciId)
        {
            var ayBasi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            // İçinde bulunduğumuz ay dahil 6 aylık pencere (5 ay öncesinin ilk gününden başlar).
            var altiAyOnce = ayBasi.AddMonths(-5);

            // 1) Özetler, aylık grafik ham verisi ve son listeler repository üzerinden okunur.
            var buAyOzet = await _panelRepository.BuAyOzetiniGetirAsync(kullaniciId, ayBasi);
            var borcOzet = await _panelRepository.BorcOzetiniGetirAsync(kullaniciId);
            var aylikVeri = await _panelRepository.AylikGrafikVerisiniGetirAsync(kullaniciId, altiAyOnce);
            var sonIslemler = await _panelRepository.SonIslemleriGetirAsync(kullaniciId);
            var yaklasanBorclar = await _panelRepository.YaklasanBorclariGetirAsync(kullaniciId);

            var vm = new DashboardViewModel
            {
                BuAyGelir = buAyOzet.Gelir,
                BuAyGider = buAyOzet.Gider,
                ToplamOdenmemisBorc = borcOzet.ToplamOdenmemisBorc,
                AcilBorcSayisi = borcOzet.AcilBorcSayisi,
                SonIslemler = sonIslemler,
                YaklasanBorclar = yaklasanBorclar
            };

            // 2) Grafik etiketlerini eskiden yeniye (5 ay önceden bu aya) oluştur.
            //    İşlem olmayan aylar SQL'den gelmediği için burada 0 olarak doldurulur; grafikte eksen atlamaz.
            for (int i = 5; i >= 0; i--)
            {
                var ayTarihi = ayBasi.AddMonths(-i);
                vm.GrafikAylar.Add(ayTarihi.ToString("MMM yyyy", TurkceKultur));

                if (aylikVeri.TryGetValue((ayTarihi.Year, ayTarihi.Month), out var deger))
                {
                    vm.GrafikGelirler.Add(deger.Gelir);
                    vm.GrafikGiderler.Add(deger.Gider);
                }
                else
                {
                    vm.GrafikGelirler.Add(0);
                    vm.GrafikGiderler.Add(0);
                }
            }

            return vm;
        }
    }
}
