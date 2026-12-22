using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IHatirlaticiService"/> uygulaması.
    /// Hatırlatıcı kayıtlarının iş kurallarını ve IDOR'a karşı cari sahiplik doğrulamasını uygular;
    /// SQL erişimi için <see cref="IHatirlaticiRepository"/> ve <see cref="ICariRepository"/> kullanır.
    /// </summary>
    public class HatirlaticiService : IHatirlaticiService
    {
        private const int VarsayilanSayfaBoyutu = 10;

        private readonly IHatirlaticiRepository _hatirlaticiRepository;
        private readonly ICariRepository _cariRepository;

        public HatirlaticiService(IHatirlaticiRepository hatirlaticiRepository, ICariRepository cariRepository)
        {
            _hatirlaticiRepository = hatirlaticiRepository;
            _cariRepository = cariRepository;
        }

        /// <inheritdoc />
        public async Task<HatirlaticiListeViewModel> ListeGetirAsync(
            int kullaniciId, string? arama, string? durum, string sirala, int sayfa)
        {
            if (sayfa < 1)
                sayfa = 1;

            // 1) Özet kartlar (filtrelerden bağımsız olarak kullanıcının tüm bekleyen/geciken/yaklaşan borçları)
            var ozet = await _hatirlaticiRepository.OzetGetirAsync(kullaniciId);

            // 2) Aktif filtre ve sıralamaya göre sayfalanmış liste
            var (satirlar, toplamKayit) = await _hatirlaticiRepository.ListeGetirAsync(
                kullaniciId, arama, durum, sirala, sayfa, VarsayilanSayfaBoyutu);

            return new HatirlaticiListeViewModel
            {
                Hatirlaticilar = satirlar,
                Arama = arama,
                Durum = durum,
                Sirala = sirala,
                ToplamBekleyenTutar = ozet.ToplamBekleyenTutar,
                GecikenSayisi = ozet.GecikenSayisi,
                YaklasanSayisi = ozet.YaklasanSayisi,
                Sayfa = sayfa,
                SayfaBoyutu = VarsayilanSayfaBoyutu,
                ToplamKayit = toplamKayit
            };
        }

        /// <inheritdoc />
        public async Task<HatirlaticiFormViewModel> YeniFormHazirlaAsync(int kullaniciId)
        {
            return new HatirlaticiFormViewModel
            {
                Cariler = await _cariRepository.SecenekleriGetirAsync(kullaniciId)
            };
        }

        /// <inheritdoc />
        public async Task<HatirlaticiFormViewModel?> FormIcinGetirAsync(int hatirlaticiId, int kullaniciId)
        {
            var vm = await _hatirlaticiRepository.GetirAsync(hatirlaticiId, kullaniciId);
            if (vm is null)
                return null;

            vm.Cariler = await _cariRepository.SecenekleriGetirAsync(kullaniciId);
            return vm;
        }

        /// <inheritdoc />
        public Task<List<SecenekItem>> CariSecenekleriniGetirAsync(int kullaniciId)
            => _cariRepository.SecenekleriGetirAsync(kullaniciId);

        /// <inheritdoc />
        public async Task<bool> CariSecimiGecerliMiAsync(int? cariId, int kullaniciId)
        {
            // Cari seçimi opsiyoneldir; boşsa kontrol gerekmez.
            if (!cariId.HasValue)
                return true;

            // IDOR koruması: formdan elle başka bir kullanıcının CariId'si gönderilmiş olabilir.
            return await _cariRepository.KullaniciyaAitMiAsync(cariId.Value, kullaniciId);
        }

        /// <inheritdoc />
        public async Task<(IslemSonucu Sonuc, string? HataAlani)> EkleAsync(int kullaniciId, HatirlaticiFormViewModel model)
        {
            if (!await CariSecimiGecerliMiAsync(model.CariId, kullaniciId))
                return (IslemSonucu.Hata("Geçersiz cari hesap seçimi."), nameof(model.CariId));

            await _hatirlaticiRepository.EkleAsync(kullaniciId, model);
            return (IslemSonucu.Ok("Ödeme hatırlatıcısı başarıyla eklendi."), null);
        }

        /// <inheritdoc />
        public async Task<(IslemSonucu Sonuc, string? HataAlani)> GuncelleAsync(int kullaniciId, HatirlaticiFormViewModel model)
        {
            if (!await CariSecimiGecerliMiAsync(model.CariId, kullaniciId))
                return (IslemSonucu.Hata("Geçersiz cari hesap seçimi."), nameof(model.CariId));

            bool guncellendi = await _hatirlaticiRepository.GuncelleAsync(kullaniciId, model);
            return guncellendi
                ? (IslemSonucu.Ok("Ödeme hatırlatıcısı güncellendi."), null)
                : (IslemSonucu.Hata("Hatırlatıcı güncellenemedi."), null);
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> OdendiIsaretleAsync(int hatirlaticiId, int kullaniciId)
        {
            bool guncellendi = await _hatirlaticiRepository.OdendiIsaretleAsync(hatirlaticiId, kullaniciId);
            return guncellendi
                ? IslemSonucu.Ok("Ödeme 'Ödendi' olarak işaretlendi.")
                : IslemSonucu.Hata("Kayıt bulunamadı.");
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> SilAsync(int hatirlaticiId, int kullaniciId)
        {
            bool silindi = await _hatirlaticiRepository.SilAsync(hatirlaticiId, kullaniciId);
            return silindi
                ? IslemSonucu.Ok("Ödeme hatırlatıcısı silindi.")
                : IslemSonucu.Hata("Kayıt bulunamadı veya yetkiniz yok.");
        }

        /// <inheritdoc />
        public Task<int> YaklasanBildirimSayisiAsync(int kullaniciId)
            => _hatirlaticiRepository.YaklasanBildirimSayisiAsync(kullaniciId);
    }
}
