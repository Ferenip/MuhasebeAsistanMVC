using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.Services.Asistan;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IFinansAsistaniService"/> uygulaması: sohbet akışını ve sahiplik kurallarını yönetir.
    /// Veritabanı işlemleri için <see cref="IAsistanRepository"/>, analiz cevabı üretimi için
    /// <see cref="IAsistanCevapMotoru"/> bileşenini kullanır; bu sınıfta SQL veya analiz kuralı bulunmaz.
    /// </summary>
    public class FinansAsistaniService : IFinansAsistaniService
    {
        private readonly IAsistanRepository _asistanRepo;
        private readonly IAsistanCevapMotoru _cevapMotoru;

        public FinansAsistaniService(IAsistanRepository asistanRepo, IAsistanCevapMotoru cevapMotoru)
        {
            _asistanRepo = asistanRepo;
            _cevapMotoru = cevapMotoru;
        }

        /// <inheritdoc />
        public Task<List<AsistanSohbetOzetViewModel>> SohbetleriGetirAsync(int kullaniciId)
            => _asistanRepo.SohbetleriGetirAsync(kullaniciId);

        /// <inheritdoc />
        public Task<string?> SohbetBasliginiGetirAsync(int kullaniciId, int sohbetId)
            => _asistanRepo.SohbetBasliginiGetirAsync(kullaniciId, sohbetId);

        /// <inheritdoc />
        public Task<List<AsistanMesajViewModel>> SohbetMesajlariniGetirAsync(int kullaniciId, int sohbetId)
            => _asistanRepo.MesajlariGetirAsync(kullaniciId, sohbetId);

        /// <inheritdoc />
        public async Task<int> SoruSorVeKaydetAsync(int kullaniciId, int? sohbetId, string soru)
        {
            string temizSoru = soru.Trim();

            // 1) Kural tabanlı yerel analiz motorundan cevabı üret
            string cevap = await _cevapMotoru.CevapUretAsync(kullaniciId, temizSoru);

            // 2) Mevcut sohbet belirtildiyse gerçekten bu kullanıcıya ait mi doğrula (IDOR koruması)
            int hedefSohbetId = 0;
            if (sohbetId.HasValue && sohbetId.Value > 0)
            {
                var sahipMi = await _asistanRepo.SohbetBasliginiGetirAsync(kullaniciId, sohbetId.Value);
                if (sahipMi != null)
                    hedefSohbetId = sohbetId.Value;
            }

            // 3) Geçerli sohbet yoksa sorudan kısa başlık üretip yeni sohbet aç; varsa son mesaj tarihini güncelle
            if (hedefSohbetId == 0)
            {
                string baslik = AsistanMetinYardimcisi.BaslikOlustur(temizSoru);
                hedefSohbetId = await _asistanRepo.YeniSohbetEkleAsync(kullaniciId, baslik);
            }
            else
            {
                await _asistanRepo.SohbetTarihiniGuncelleAsync(kullaniciId, hedefSohbetId);
            }

            // 4) Soru-cevap çiftini geçmiş tablosuna kaydet
            await _asistanRepo.MesajEkleAsync(kullaniciId, hedefSohbetId, temizSoru, cevap);

            return hedefSohbetId;
        }

        /// <inheritdoc />
        public Task<bool> MesajSilAsync(int gecmisId, int kullaniciId)
            => _asistanRepo.MesajSilAsync(gecmisId, kullaniciId);

        /// <inheritdoc />
        public Task<bool> SohbetSilAsync(int sohbetId, int kullaniciId)
            => _asistanRepo.SohbetSilAsync(sohbetId, kullaniciId);

        /// <inheritdoc />
        public Task GecmisiTemizleAsync(int kullaniciId)
            => _asistanRepo.GecmisiTemizleAsync(kullaniciId);
    }
}
