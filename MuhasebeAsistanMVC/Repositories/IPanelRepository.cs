using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Kullanıcı ana paneli (Dashboard) için gerekli özet, grafik ve son kayıt sorgularının sözleşmesi.
    /// Tüm sorgular yalnızca ilgili <c>kullaniciId</c>'ye ait verileri okur (IDOR koruması).
    /// </summary>
    public interface IPanelRepository
    {
        /// <summary>Verilen ay başından itibaren kullanıcının toplam gelir ve gider tutarlarını getirir.</summary>
        Task<(decimal Gelir, decimal Gider)> BuAyOzetiniGetirAsync(int kullaniciId, DateTime ayBasi);

        /// <summary>Ödenmemiş borç hatırlatıcılarının toplam tutarını ve bildirim süresi gelmiş acil borç sayısını getirir.</summary>
        Task<(decimal ToplamOdenmemisBorc, int AcilBorcSayisi)> BorcOzetiniGetirAsync(int kullaniciId);

        /// <summary>
        /// Belirtilen başlangıç tarihinden itibaren işlemlerin yıl-ay bazında gruplanmış gelir/gider toplamlarını döner.
        /// İşlem yapılmayan aylar sözlükte yer almaz; boş ayları sıfırla doldurma işi servis katmanındadır.
        /// </summary>
        Task<Dictionary<(int Yil, int Ay), (decimal Gelir, decimal Gider)>> AylikGrafikVerisiniGetirAsync(
            int kullaniciId, DateTime baslangicTarihi);

        /// <summary>Kullanıcının en güncel 5 mali hareketini getirir.</summary>
        Task<List<IslemListeSatirViewModel>> SonIslemleriGetirAsync(int kullaniciId);

        /// <summary>Kullanıcının ödenmemiş borç hatırlatıcıları arasından vadesi en yakın 5 kaydı getirir.</summary>
        Task<List<YaklasanBorcOzetViewModel>> YaklasanBorclariGetirAsync(int kullaniciId);
    }
}
