using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Mali hareketler (gelir/gider işlemleri) modülünün iş mantığı sözleşmesi.
    /// Controller'dan gelen filtreleme, doğrulama (tür, kategori uyumu, cari sahipliği) ve CRUD akışlarını yönetir.
    /// </summary>
    public interface IIslemService
    {
        /// <summary>
        /// Kullanıcının filtrelenmiş ve sayfalanmış mali hareket listesini, kategori seçeneklerini ve
        /// filtreli toplam gelir/gider özetini tek bir ViewModel içinde döner.
        /// </summary>
        Task<IslemListeViewModel> ListeGetirAsync(
            int kullaniciId,
            string? arama,
            string? tur,
            int? kategoriId,
            DateTime? baslangicTarihi,
            DateTime? bitisTarihi,
            string sirala,
            int sayfa);

        /// <summary>Yeni mali hareket ekleme ekranı için kategori ve cari seçenekleri dolu boş bir form modeli hazırlar.</summary>
        Task<IslemFormViewModel> YeniFormGetirAsync(int kullaniciId);

        /// <summary>
        /// Düzenleme ekranı için istenen işlemi seçenek listeleriyle birlikte getirir.
        /// Kayıt yoksa veya kullanıcıya ait değilse <c>null</c> döner.
        /// </summary>
        Task<IslemFormViewModel?> DuzenlemeFormuGetirAsync(int islemId, int kullaniciId);

        /// <summary>
        /// Doğrulama hatası sonrası form yeniden gösterilirken kaybolan açılır liste (kategori ve cari) seçeneklerini doldurur.
        /// </summary>
        Task FormSecenekleriniDoldurAsync(IslemFormViewModel model, int kullaniciId);

        /// <summary>
        /// Formun veritabanı bağımlı iş kurallarını kontrol eder:
        /// işlem türü (Gelir/Gider), kategorinin aktiflik ve tür uyumu, seçildiyse carinin kullanıcıya ait olması (IDOR).
        /// </summary>
        /// <returns>Her alan için doğrulama hatası çiftleri; liste boşsa iş kuralları açısından sorun yoktur.</returns>
        Task<List<(string Alan, string Hata)>> FormuDogrulaAsync(int kullaniciId, IslemFormViewModel model);

        /// <summary>Doğrulanmış mali hareketi veritabanına kaydeder.</summary>
        Task<IslemSonucu> EkleAsync(int kullaniciId, IslemFormViewModel model);

        /// <summary>Kullanıcıya ait mevcut bir mali hareketi günceller.</summary>
        Task<IslemSonucu> GuncelleAsync(int kullaniciId, IslemFormViewModel model);

        /// <summary>Kullanıcıya ait mali hareketi siler; kayıt bulunamazsa veya başkasına aitse hata döner.</summary>
        Task<IslemSonucu> SilAsync(int islemId, int kullaniciId);
    }
}
