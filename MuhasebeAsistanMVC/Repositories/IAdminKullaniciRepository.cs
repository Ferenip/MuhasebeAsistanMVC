using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Yönetim panelindeki kullanıcı (işletme hesabı) yönetimi için veri erişim sözleşmesi.
    /// Yönetici tüm hesaplara erişebildiği için burada <c>KullaniciId</c> sahiplik filtresi yoktur;
    /// yetki kontrolü controller'daki <c>[Authorize(Roles = "Admin")]</c> ile yapılır.
    /// </summary>
    public interface IAdminKullaniciRepository
    {
        /// <summary>
        /// Arama / durum / rol filtreleriyle süzülmüş, sıralanmış ve sayfalanmış kullanıcı listesini
        /// filtreye uyan toplam kayıt sayısıyla birlikte getirir.
        /// </summary>
        /// <param name="arama">Ad soyad, işletme adı, kullanıcı adı veya e-posta içinde aranacak metin (boşsa uygulanmaz).</param>
        /// <param name="durum">"Aktif" veya "Pasif"; başka değer filtre uygulamaz.</param>
        /// <param name="rol">"Admin" veya "Kullanici"; başka değer filtre uygulamaz.</param>
        /// <param name="sirala">Sıralama anahtarı (eski, ad_asc, isletme_asc); bilinmeyen değer "en yeni" sırasına düşer.</param>
        /// <param name="sayfa">1 tabanlı sayfa numarası (servis en az 1 olmasını garanti eder).</param>
        /// <param name="sayfaBoyutu">Sayfa başına kayıt sayısı.</param>
        Task<(List<AdminKullaniciSatirViewModel> Satirlar, int ToplamKayit)> ListeGetirAsync(
            string? arama, string? durum, string? rol, string sirala, int sayfa, int sayfaBoyutu);

        /// <summary>
        /// Kullanıcının aktif/pasif durumunu tersine çevirir.
        /// Etkilenen satır sayısını döner; 0 ise böyle bir kullanıcı yoktur.
        /// </summary>
        Task<int> DurumDegistirAsync(int kullaniciId);

        /// <summary>
        /// Düzenleme formu için tek bir kullanıcı kaydını getirir; bulunamazsa <c>null</c> döner.
        /// </summary>
        Task<AdminKullaniciFormViewModel?> GetirAsync(int kullaniciId);

        /// <summary>
        /// <c>Roller</c> tablosundaki tüm rolleri açılır liste seçeneği olarak döner.
        /// </summary>
        Task<List<SecenekItem>> RolleriGetirAsync();

        /// <summary>
        /// Verilen <paramref name="rolId"/> değerinin <c>Roller</c> tablosunda tanımlı olup olmadığını kontrol eder.
        /// </summary>
        Task<bool> RolVarMiAsync(int rolId);

        /// <summary>
        /// Kullanıcının temel profil, rol ve aktiflik bilgilerini günceller; etkilenen satır sayısını döner.
        /// </summary>
        Task<int> GuncelleAsync(
            int kullaniciId,
            string adSoyad,
            string isletmeAdi,
            string eposta,
            string? telefon,
            int rolId,
            bool aktifMi);
    }
}
