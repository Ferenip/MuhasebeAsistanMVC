namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>Excel dışa aktarımında "Mali Hareketler" sekmesine yazılacak tek bir işlem satırı.</summary>
    public sealed record RaporIslemSatiri(
        DateTime Tarih,
        string Tur,
        string Kategori,
        string Cari,
        decimal Tutar,
        string FaturaNo,
        string Aciklama);

    /// <summary>Excel dışa aktarımında "Ödeme Hatırlatıcıları" sekmesine yazılacak tek bir borç satırı.</summary>
    public sealed record RaporBorcSatiri(
        string Baslik,
        string Cari,
        decimal Tutar,
        DateTime Vade,
        bool OdendiMi,
        string Aciklama);

    /// <summary>
    /// Excel finans raporu için gereken verileri veritabanından çeken repository sözleşmesi.
    /// Tüm sorgular yalnızca oturumdaki <c>kullaniciId</c>'nin kayıtlarını döner (IDOR koruması).
    /// </summary>
    public interface IRaporRepository
    {
        /// <summary>Kullanıcının tüm mali hareketlerini yeniden eskiye sıralı olarak getirir.</summary>
        Task<List<RaporIslemSatiri>> IslemleriGetirAsync(int kullaniciId);

        /// <summary>Kullanıcının tüm ödeme hatırlatıcılarını (önce ödenmemişler, sonra vade sırasıyla) getirir.</summary>
        Task<List<RaporBorcSatiri>> BorclariGetirAsync(int kullaniciId);
    }
}
