using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Ödeme hatırlatıcıları modülünün iş kuralları sözleşmesi.
    /// Liste, özet kartlar, CRUD işlemleri, cari sahiplik doğrulaması (IDOR) ve üst bar bildirim rozetini yönetir.
    /// </summary>
    public interface IHatirlaticiService
    {
        /// <summary>Özet kartları, filtreli/sayfalanmış hatırlatıcı listesi ve sayfalama bilgilerini tek ViewModel'de toplar.</summary>
        Task<HatirlaticiListeViewModel> ListeGetirAsync(int kullaniciId, string? arama, string? durum, string sirala, int sayfa);

        /// <summary>Yeni hatırlatıcı formu için kullanıcının cari hesap listesi doldurulmuş boş bir form modeli hazırlar.</summary>
        Task<HatirlaticiFormViewModel> YeniFormHazirlaAsync(int kullaniciId);

        /// <summary>Düzenleme formu için hatırlatıcıyı ve cari seçeneklerini getirir; kayıt yoksa veya kullanıcıya ait değilse <c>null</c> döner.</summary>
        Task<HatirlaticiFormViewModel?> FormIcinGetirAsync(int hatirlaticiId, int kullaniciId);

        /// <summary>Doğrulama hatasıyla forma geri dönüldüğünde cari açılır listesini yeniden doldurmak için kullanıcının carilerini getirir.</summary>
        Task<List<SecenekItem>> CariSecenekleriniGetirAsync(int kullaniciId);

        /// <summary>
        /// Formdan gelen opsiyonel <paramref name="cariId"/> değerinin gerçekten oturumdaki kullanıcıya ait olup olmadığını doğrular.
        /// Cari seçilmemişse (<c>null</c>) geçerli sayılır.
        /// </summary>
        Task<bool> CariSecimiGecerliMiAsync(int? cariId, int kullaniciId);

        /// <summary>
        /// Yeni ödeme hatırlatıcısı ekler. Seçilen cari kullanıcıya ait değilse <c>HataAlani</c> ile birlikte hata döner.
        /// </summary>
        Task<(IslemSonucu Sonuc, string? HataAlani)> EkleAsync(int kullaniciId, HatirlaticiFormViewModel model);

        /// <summary>
        /// Mevcut ödeme hatırlatıcısını günceller. Cari sahiplik hatasında <c>HataAlani</c> döner; kayıt bulunamazsa genel hata döner.
        /// </summary>
        Task<(IslemSonucu Sonuc, string? HataAlani)> GuncelleAsync(int kullaniciId, HatirlaticiFormViewModel model);

        /// <summary>Ödeme hatırlatıcısını ödendi olarak işaretler.</summary>
        Task<IslemSonucu> OdendiIsaretleAsync(int hatirlaticiId, int kullaniciId);

        /// <summary>Ödeme hatırlatıcısını siler.</summary>
        Task<IslemSonucu> SilAsync(int hatirlaticiId, int kullaniciId);

        /// <summary>
        /// Üst çubuktaki zil rozetinde gösterilecek yaklaşan/geciken ödeme sayısını döner.
        /// <see cref="Filters.YaklasanBildirimFilter"/> her kullanıcı isteğinde bu metodu çağırır.
        /// </summary>
        Task<int> YaklasanBildirimSayisiAsync(int kullaniciId);
    }
}
