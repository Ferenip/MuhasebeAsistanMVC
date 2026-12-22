using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Mali hareket (FinansalIslemler tablosu) türü sabitleri. Veritabanında ve formlarda bu iki değer kullanılır.
    /// </summary>
    public static class IslemTurleri
    {
        public const string Gelir = "Gelir";
        public const string Gider = "Gider";
    }

    /// <summary>
    /// Mali hareketler (gelir/gider işlemleri) tablosuna erişim sözleşmesi.
    /// Tüm sorgular <c>kullaniciId</c> ile sınırlıdır; bir kullanıcı başkasının işlemini göremez/değiştiremez (IDOR koruması).
    /// </summary>
    public interface IIslemRepository
    {
        /// <summary>
        /// Filtrelenmiş ve sayfalanmış işlem listesini, filtreye uyan toplam kayıt sayısı ile
        /// filtreli toplam gelir/gider tutarlarıyla birlikte getirir.
        /// </summary>
        /// <param name="tur">Yalnızca "Gelir" veya "Gider" dikkate alınır; başka değer filtre uygulamaz.</param>
        /// <param name="sirala">tarih_asc / tutar_desc / tutar_asc; bilinmeyen değer tarih_desc gibi davranır (SQL beyaz listesi).</param>
        Task<(List<IslemListeSatirViewModel> Satirlar, int ToplamKayit, decimal ToplamGelir, decimal ToplamGider)> ListeGetirAsync(
            int kullaniciId, string? arama, string? tur, int? kategoriId,
            DateTime? baslangicTarihi, DateTime? bitisTarihi,
            string sirala, int sayfa, int sayfaBoyutu);

        /// <summary>Tek bir işlemi form modeli olarak getirir; kullanıcıya ait değilse veya yoksa <c>null</c> döner (seçenek listeleri boş gelir).</summary>
        Task<IslemFormViewModel?> GetirAsync(int islemId, int kullaniciId);

        /// <summary>Yeni işlem ekler.</summary>
        Task EkleAsync(int kullaniciId, IslemFormViewModel model);

        /// <summary>İşlemi günceller; kayıt kullanıcıya ait değilse (etkilenen satır yoksa) <c>false</c> döner.</summary>
        Task<bool> GuncelleAsync(int kullaniciId, IslemFormViewModel model);

        /// <summary>İşlemi siler; kayıt kullanıcıya ait değilse <c>false</c> döner.</summary>
        Task<bool> SilAsync(int islemId, int kullaniciId);
    }
}
