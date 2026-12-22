using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Yönetim (Admin) panelinin tüm iş kurallarını ve koordinasyonunu üstlenen servis sözleşmesi.
    /// <see cref="Controllers.AdminController"/> yalnızca bu arayüzü çağırır; SQL veya iş kuralı bilmez.
    /// </summary>
    public interface IAdminService
    {
        /// <summary>
        /// Sistem dashboard'unu doldurur: anonim sayaçlar, son 6 ayın eksiksiz kayıt grafiği ve son 6 yeni işletme.
        /// </summary>
        Task<AdminDashboardViewModel> DashboardGetirAsync();

        /// <summary>
        /// Filtrelenmiş, sıralanmış ve sayfalanmış kullanıcı yönetimi ekran modelini döner.
        /// </summary>
        Task<AdminKullaniciListeViewModel> KullanicilariGetirAsync(
            string? arama, string? durum, string? rol, string sirala, int sayfa);

        /// <summary>
        /// Hedef kullanıcının aktif/pasif durumunu tersine çevirir.
        /// Yöneticinin kendi hesabını pasife almasına izin vermez.
        /// </summary>
        /// <param name="hedefKullaniciId">Durumu değiştirilecek kullanıcının Id'si.</param>
        /// <param name="oturumAdminId">İşlemi yapan yöneticinin oturumdaki Id'si.</param>
        Task<IslemSonucu> KullaniciDurumDegistirAsync(int hedefKullaniciId, int oturumAdminId);

        /// <summary>
        /// Düzenleme formu için tek bir kullanıcıyı rol seçenekleriyle birlikte getirir; bulunamazsa <c>null</c> döner.
        /// </summary>
        Task<AdminKullaniciFormViewModel?> KullaniciGetirAsync(int kullaniciId, int oturumAdminId);

        /// <summary>
        /// Rol açılır listesi seçeneklerini döner (doğrulama hatasında formu yeniden doldurmak için).
        /// </summary>
        Task<List<SecenekItem>> RolSecenekleriniGetirAsync();

        /// <summary>
        /// Kullanıcının ad-soyad, işletme, iletişim, rol ve aktiflik bilgilerini iş kurallarıyla doğrulayıp günceller.
        /// Yöneticinin kendi rolünü düşürmesini veya kendini pasife almasını engeller; e-posta tekilliğini denetler.
        /// </summary>
        Task<(IslemSonucu Sonuc, string? HataAlani)> KullaniciGuncelleAsync(AdminKullaniciFormViewModel model, int oturumAdminId);

        /// <summary>
        /// Hedef kullanıcıyı ve ilişkili tüm verilerini SQL transaction içinde kalıcı olarak siler.
        /// Yöneticinin kendi hesabını silmesine izin vermez.
        /// </summary>
        Task<IslemSonucu> KullaniciSilAsync(int hedefKullaniciId, int oturumAdminId);

        /// <summary>
        /// Filtrelenmiş ve sayfalanmış ortak kategoriler ekran modelini döner.
        /// </summary>
        Task<AdminKategoriListeViewModel> KategorileriGetirAsync(
            string? arama, string? tur, string? durum, int sayfa);

        /// <summary>
        /// Düzenleme formu için tek bir kategoriyi getirir; bulunamazsa <c>null</c> döner.
        /// </summary>
        Task<AdminKategoriFormViewModel?> KategoriGetirAsync(int kategoriId);

        /// <summary>
        /// Yeni ortak kategori ekler: türün Gelir/Gider olduğunu ve aynı türde ad çakışması olmadığını doğrular.
        /// </summary>
        /// <returns>
        /// İşlem sonucu ve form alanı doğrulama hatası varsa ilgili alan adı (<c>Tur</c> veya <c>KategoriAdi</c>);
        /// alan hatası yoksa <c>HataAlani</c> <c>null</c> döner.
        /// </returns>
        Task<(IslemSonucu Sonuc, string? HataAlani)> KategoriEkleAsync(AdminKategoriFormViewModel model);

        /// <summary>
        /// Mevcut ortak kategoriyi günceller: tür doğrulaması ve başka kayıtla ad çakışması kontrolü yapar.
        /// </summary>
        /// <returns>
        /// İşlem sonucu ve form alanı doğrulama hatası varsa ilgili alan adı;
        /// kayıt bulunamadıysa <c>Basarili = false</c> ve <c>HataAlani = null</c> döner.
        /// </returns>
        Task<(IslemSonucu Sonuc, string? HataAlani)> KategoriGuncelleAsync(AdminKategoriFormViewModel model);

        /// <summary>Kategorinin aktif/pasif durumunu tersine çevirir.</summary>
        Task<IslemSonucu> KategoriDurumDegistirAsync(int kategoriId);

        /// <summary>
        /// Mali hareketlerde kullanılmayan kategoriyi siler; kullanımda olan kategori için açıklayıcı hata döner.
        /// </summary>
        Task<IslemSonucu> KategoriSilAsync(int kategoriId);
    }
}
