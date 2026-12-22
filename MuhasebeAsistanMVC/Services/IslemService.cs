using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IIslemService"/> uygulaması.
    /// Mali hareketlerin iş kurallarını (tür geçerliliği, aktif kategori-tür uyumu, cari IDOR koruması) ve
    /// kullanıcıya dönen Türkçe sonuç mesajlarını yönetir; SQL sorgularını repository katmanına bırakır.
    /// </summary>
    public class IslemService : IIslemService
    {
        private const int SayfaBoyutu = 10;

        private readonly IIslemRepository _islemRepository;
        private readonly IKategoriRepository _kategoriRepository;
        private readonly ICariRepository _cariRepository;

        public IslemService(
            IIslemRepository islemRepository,
            IKategoriRepository kategoriRepository,
            ICariRepository cariRepository)
        {
            _islemRepository = islemRepository;
            _kategoriRepository = kategoriRepository;
            _cariRepository = cariRepository;
        }

        /// <inheritdoc />
        public async Task<IslemListeViewModel> ListeGetirAsync(
            int kullaniciId,
            string? arama,
            string? tur,
            int? kategoriId,
            DateTime? baslangicTarihi,
            DateTime? bitisTarihi,
            string sirala,
            int sayfa)
        {
            // URL'den 0 veya negatif sayfa numarası gelirse OFFSET negatif olmasın diye 1'e çekilir.
            if (sayfa < 1)
                sayfa = 1;

            var kategoriler = await _kategoriRepository.AktifSecenekleriGetirAsync();
            var (satirlar, toplamKayit, toplamGelir, toplamGider) = await _islemRepository.ListeGetirAsync(
                kullaniciId, arama, tur, kategoriId, baslangicTarihi, bitisTarihi, sirala, sayfa, SayfaBoyutu);

            return new IslemListeViewModel
            {
                Arama = arama,
                Tur = tur,
                KategoriId = kategoriId,
                BaslangicTarihi = baslangicTarihi,
                BitisTarihi = bitisTarihi,
                Sirala = sirala,
                Sayfa = sayfa,
                SayfaBoyutu = SayfaBoyutu,
                Kategoriler = kategoriler,
                ToplamKayit = toplamKayit,
                FiltreliToplamGelir = toplamGelir,
                FiltreliToplamGider = toplamGider,
                Islemler = satirlar
            };
        }

        /// <inheritdoc />
        public async Task<IslemFormViewModel> YeniFormGetirAsync(int kullaniciId)
        {
            var model = new IslemFormViewModel();
            await FormSecenekleriniDoldurAsync(model, kullaniciId);
            return model;
        }

        /// <inheritdoc />
        public async Task<IslemFormViewModel?> DuzenlemeFormuGetirAsync(int islemId, int kullaniciId)
        {
            var model = await _islemRepository.GetirAsync(islemId, kullaniciId);
            if (model == null)
                return null;

            await FormSecenekleriniDoldurAsync(model, kullaniciId);
            return model;
        }

        /// <inheritdoc />
        public async Task FormSecenekleriniDoldurAsync(IslemFormViewModel model, int kullaniciId)
        {
            model.Kategoriler = await _kategoriRepository.AktifSecenekleriGetirAsync();
            model.Cariler = await _cariRepository.SecenekleriGetirAsync(kullaniciId);
        }

        /// <inheritdoc />
        public async Task<List<(string Alan, string Hata)>> FormuDogrulaAsync(int kullaniciId, IslemFormViewModel model)
        {
            var hatalar = new List<(string Alan, string Hata)>();

            // 1) İşlem türü yalnızca Gelir veya Gider olabilir (form manipülasyonu koruması).
            if (model.IslemTuru != IslemTurleri.Gelir && model.IslemTuru != IslemTurleri.Gider)
                hatalar.Add((nameof(model.IslemTuru), "Geçersiz işlem türü."));

            // 2) Seçilen kategori aktif olmalı ve seçilen işlem türüyle aynı türde olmalı.
            bool kategoriUygun = await _kategoriRepository.TurIleUyumluVeAktifMiAsync(
                model.KategoriId,
                model.IslemTuru ?? string.Empty);

            if (!kategoriUygun)
                hatalar.Add((nameof(model.KategoriId), "Seçilen kategori işlem türü ile uyuşmuyor veya pasif."));

            // 3) IDOR koruması: Cari seçildiyse gerçekten oturumdaki kullanıcıya ait olmalı.
            if (model.CariId.HasValue)
            {
                bool cariKullaniciyaAit = await _cariRepository.KullaniciyaAitMiAsync(model.CariId.Value, kullaniciId);
                if (!cariKullaniciyaAit)
                    hatalar.Add((nameof(model.CariId), "Geçersiz cari hesap seçimi."));
            }

            return hatalar;
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> EkleAsync(int kullaniciId, IslemFormViewModel model)
        {
            await _islemRepository.EkleAsync(kullaniciId, model);
            return IslemSonucu.Ok("Mali hareket başarıyla kaydedildi.");
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> GuncelleAsync(int kullaniciId, IslemFormViewModel model)
        {
            bool guncellendi = await _islemRepository.GuncelleAsync(kullaniciId, model);
            return guncellendi
                ? IslemSonucu.Ok("Mali hareket güncellendi.")
                : IslemSonucu.Hata("Mali hareket güncellenemedi.");
        }

        /// <inheritdoc />
        public async Task<IslemSonucu> SilAsync(int islemId, int kullaniciId)
        {
            bool silindi = await _islemRepository.SilAsync(islemId, kullaniciId);
            return silindi
                ? IslemSonucu.Ok("Mali hareket silindi.")
                : IslemSonucu.Hata("Kayıt bulunamadı veya yetkiniz yok.");
        }
    }
}
