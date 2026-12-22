using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>Kullanıcının tüm zamanlar toplam gelir, gider ve işlem adedi özeti.</summary>
    public sealed record GenelFinansOzeti(
        decimal ToplamGelir,
        decimal ToplamGider,
        int ToplamIslemSayisi);

    /// <summary>Günlük/haftalık/aylık grafik serilerini hesaplamak için çekilen tekil hareket satırı.</summary>
    public sealed record FinansalHareketOzetSatiri(
        DateTime Tarih,
        string IslemTuru,
        decimal Tutar);

    /// <summary>
    /// Profil sayfasının ihtiyaç duyduğu kullanıcı bilgileri ve kazanç özet sorgularının sözleşmesi.
    /// Tüm sorgular oturumdaki <c>kullaniciId</c> ile sınırlandırılır (IDOR koruması).
    /// </summary>
    public interface IProfilRepository
    {
        /// <summary>Kullanıcının profil formunda gösterilecek hesap bilgilerini getirir; kayıt yoksa <c>null</c> döner.</summary>
        Task<ProfilBilgiViewModel?> ProfilBilgisiGetirAsync(int kullaniciId);

        /// <summary>Kullanıcının tüm zamanlar toplam gelir, toplam gider ve toplam işlem sayısını hesaplar.</summary>
        Task<GenelFinansOzeti> GenelFinansOzetiGetirAsync(int kullaniciId);

        /// <summary>
        /// Verilen başlangıç tarihinden itibaren kullanıcının tüm finansal hareketlerini getirir.
        /// Günlük, haftalık ve aylık seriler tek sorgudan çekilen bu veriyle servis katmanında gruplanır.
        /// </summary>
        Task<List<FinansalHareketOzetSatiri>> DonemHareketleriniGetirAsync(int kullaniciId, DateTime baslangicTarihi);
    }
}
