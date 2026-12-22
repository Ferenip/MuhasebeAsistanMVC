using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="ICariService"/> uygulaması.
    /// Cari hesaplar üzerindeki tüm iş kurallarını (geçerli tür kontrolü, kullanıcı bazlı ad tekilliği,
    /// bağlı kayıt varken silme engeli) uygular ve veritabanı işlerini <see cref="ICariRepository"/>'ye devreder.
    /// </summary>
    public class CariService : ICariService
    {
        private const int VarsayilanSayfaBoyutu = 10;
        private const string TurMusteri = "Musteri";
        private const string TurTedarikci = "Tedarikci";

        private readonly ICariRepository _cariRepository;

        public CariService(ICariRepository cariRepository)
        {
            _cariRepository = cariRepository;
        }

        /// <inheritdoc />
        public bool TurGecerliMi(string? cariTuru)
            => cariTuru == TurMusteri || cariTuru == TurTedarikci;

        /// <inheritdoc />
        public async Task<CariListeViewModel> ListeGetirAsync(
            int kullaniciId, string? arama, string? tur, string sirala, int sayfa)
        {
            if (sayfa < 1)
                sayfa = 1;

            // Tanımsız bir tür değeri query string'den elle gönderilmişse filtreye katılmaz; tüm kayıtlar gelir.
            string? gecerliTur = TurGecerliMi(tur) ? tur : null;

            var (satirlar, toplamKayit) = await _cariRepository.ListeGetirAsync(
                kullaniciId, arama, gecerliTur, sirala, sayfa, VarsayilanSayfaBoyutu);

            return new CariListeViewModel
            {
                Cariler = satirlar,
                Arama = arama,
                Tur = tur,
                Sirala = sirala,
                Sayfa = sayfa,
                SayfaBoyutu = VarsayilanSayfaBoyutu,
                ToplamKayit = toplamKayit
            };
        }

        /// <inheritdoc />
        public Task<CariFormViewModel?> FormIcinGetirAsync(int cariId, int kullaniciId)
            => _cariRepository.GetirAsync(cariId, kullaniciId);

        /// <inheritdoc />
        public async Task<(IslemSonucu Sonuc, string? HataAlani)> EkleAsync(int kullaniciId, CariFormViewModel model)
        {
            // 1) Tür beyaz listesi: formdan gelen değer yalnızca Musteri veya Tedarikci olabilir.
            if (!TurGecerliMi(model.CariTuru))
                return (IslemSonucu.Hata("Geçersiz cari türü."), nameof(model.CariTuru));

            // 2) Kullanıcı bazlı tekillik: aynı işletmede aynı isimde ikinci bir cari açılmasına izin verilmez.
            string cariAdi = model.CariAdi.Trim();
            if (await _cariRepository.AdVarMiAsync(kullaniciId, cariAdi))
                return (IslemSonucu.Hata("Bu isimde bir cari hesabınız zaten kayıtlı."), nameof(model.CariAdi));

            await _cariRepository.EkleAsync(kullaniciId, model);
            return (IslemSonucu.Ok("Cari hesap başarıyla eklendi."), null);
        }

        /// <inheritdoc />
        public async Task<(IslemSonucu Sonuc, string? HataAlani)> GuncelleAsync(int kullaniciId, CariFormViewModel model)
        {
            // 1) Tür kontrolü
            if (!TurGecerliMi(model.CariTuru))
                return (IslemSonucu.Hata("Geçersiz cari türü."), nameof(model.CariTuru));

            // 2) Ad çakışması kontrolü: kaydın kendisi hariç tutularak başka bir cariyle çakışıp çakışmadığına bakılır.
            string cariAdi = model.CariAdi.Trim();
            if (await _cariRepository.AdVarMiAsync(kullaniciId, cariAdi, haricCariId: model.CariId))
                return (IslemSonucu.Hata("Bu isimde başka bir cari hesabınız zaten var."), nameof(model.CariAdi));

            // 3) Güncelleme: etkilenen satır yoksa kayıt silinmiştir ya da başka bir kullanıcıya aittir.
            bool guncellendi = await _cariRepository.GuncelleAsync(kullaniciId, model);
            return guncellendi
                ? (IslemSonucu.Ok("Cari hesap güncellendi."), null)
                : (IslemSonucu.Hata("Cari hesap güncellenemedi."), null);
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> SilAsync(int cariId, int kullaniciId)
        {
            // İlişkisel bütünlük: bağlı finansal işlem veya ödeme hatırlatıcısı varsa kayıt geçmişi bozulmasın diye silme engellenir.
            if (await _cariRepository.BagliKayitVarMiAsync(cariId, kullaniciId))
                return IslemSonucu.Hata("Bu cari hesaba bağlı mali hareket veya ödeme hatırlatıcısı olduğu için silinemez.");

            bool silindi = await _cariRepository.SilAsync(cariId, kullaniciId);
            return silindi
                ? IslemSonucu.Ok("Cari hesap silindi.")
                : IslemSonucu.Hata("Cari hesap bulunamadı.");
        }
    }
}
