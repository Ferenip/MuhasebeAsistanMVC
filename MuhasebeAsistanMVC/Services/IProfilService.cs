using System.Security.Claims;
using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>Profil bilgileri güncelleme işleminin sonucu: başarılıysa yenilenmiş oturum kimliğini döner.</summary>
    public sealed record ProfilBilgiGuncelleSonucu(
        bool Basarili,
        string Mesaj,
        ClaimsPrincipal? YeniPrincipal = null,
        string? HataAlani = null);

    /// <summary>Profil içi şifre değiştirme işleminin sonucu: başarısızsa alan bazlı hataları döner.</summary>
    public sealed record ProfilSifreDegistirSonucu(
        bool Basarili,
        string? Mesaj = null,
        List<AlanHatasi>? Hatalar = null);

    /// <summary>
    /// Kullanıcı profili, kazanç performansı özeti/grafikleri ve profil içi doğrulamalı şifre değiştirme
    /// iş kurallarının sözleşmesi.
    /// </summary>
    public interface IProfilService
    {
        /// <summary>
        /// Kullanıcının profil bilgilerini, tüm zamanlar/güncel kazanç özetlerini ve
        /// günlük/haftalık/aylık grafik serilerini hesaplayıp sayfa modelini döner.
        /// Kullanıcı kaydı bulunamazsa <c>null</c> döner.
        /// </summary>
        Task<ProfilSayfaViewModel?> ProfilSayfasiGetirAsync(int kullaniciId);

        /// <summary>
        /// E-posta çakışmasını kontrol edip profil bilgilerini günceller; başarılıysa üst bardaki
        /// ad/işletme bilgilerinin hemen güncellenmesi için yeni <see cref="ClaimsPrincipal"/> üretir.
        /// </summary>
        Task<ProfilBilgiGuncelleSonucu> BilgileriGuncelleAsync(
            int kullaniciId,
            string kullaniciAdi,
            string rolAdi,
            ProfilBilgiViewModel model);

        /// <summary>Şifre değiştirme sayfası için maskelenmiş e-posta bilgisini içeren modeli hazırlar.</summary>
        Task<ProfilSifreSayfaViewModel?> SifreDegistirSayfasiGetirAsync(int kullaniciId);

        /// <summary>Doğrulama hatasında formu yeniden gösterirken kullanıcının maskelenmiş e-postasını döner.</summary>
        Task<string> MaskeliEpostaGetirAsync(int kullaniciId);

        /// <summary>Oturumdaki aktif kullanıcının kayıtlı e-posta adresine 6 haneli şifre değiştirme kodu gönderir.</summary>
        Task<IslemSonucu> SifreKoduGonderAsync(int kullaniciId);

        /// <summary>Şifre politikasını denetler, e-posta doğrulama kodunu tüketir ve yeni şifre hash'ini kaydeder.</summary>
        Task<ProfilSifreDegistirSonucu> SifreDegistirAsync(
            int kullaniciId,
            string kullaniciAdi,
            ProfilSifreDegistirViewModel model);

        /// <summary>E-posta adresinin kullanıcı kısmını maskeleyerek (<c>ah***@ornek.com</c>) ekranda güvenli gösterim sağlar.</summary>
        string EpostaMaskele(string eposta);

        /// <summary>
        /// Kullanıcının mevcut şifresini doğruladıktan sonra hesabını ve ona bağlı tüm verileri kalıcı olarak siler.
        /// Şifre yanlışsa alan hatası döner; işlem başarılıysa controller oturumu sonlandırmalıdır.
        /// </summary>
        Task<(IslemSonucu Sonuc, string? HataAlani)> HesabiSilAsync(
            int kullaniciId,
            string kullaniciAdi,
            ProfilHesapSilViewModel model);
    }
}
