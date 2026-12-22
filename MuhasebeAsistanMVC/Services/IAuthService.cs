using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>Form üzerindeki belirli bir alana (veya özet alanına) bağlanacak doğrulama hatası.</summary>
    public sealed record AlanHatasi(string Alan, string Mesaj);

    /// <summary>Giriş işleminin sonucu: başarılıysa oturum çerezi için kimlik bilgisi ve özellikler döner.</summary>
    public sealed record GirisSonucu(
        bool Basarili,
        string? HataMesaji = null,
        ClaimsPrincipal? Principal = null,
        AuthenticationProperties? AuthProperties = null,
        string? RolAdi = null);

    /// <summary>Kayıt işleminin sonucu: başarısızsa alan bazlı doğrulama hatalarını taşır.</summary>
    public sealed record KayitSonucu(
        bool Basarili,
        string? Mesaj = null,
        List<AlanHatasi>? Hatalar = null);

    /// <summary>Şifre kurtarma Adım 1 (kod isteme) sonucu: başarılıysa <c>TempData</c>'da taşınacak <c>KodToken</c> döner.</summary>
    public sealed record SifreKurtarmaTalepSonucu(
        bool Basarili,
        string Mesaj,
        string? KodToken = null);

    /// <summary>Şifre kurtarma Adım 2 (kod doğrulama) sonucu: başarılıysa tek kullanımlık <c>OnayToken</c> döner.</summary>
    public sealed record KurtarmaKodDogrulamaSonucu(
        bool Basarili,
        bool TokenGecersiz,
        string Mesaj,
        string? OnayToken = null);

    /// <summary>Şifre kurtarma Adım 3 (yeni şifre belirleme) olası sonuç durumları.</summary>
    public enum YeniSifreDurum
    {
        Basarili,
        TokenGecersiz,
        SifrePolitikasiHatasi,
        KullaniciBulunamadi
    }

    /// <summary>Şifre kurtarma Adım 3 sonucu.</summary>
    public sealed record YeniSifreBelirleSonucu(
        YeniSifreDurum Durum,
        string? Mesaj = null,
        List<string>? SifreHatalari = null);

    /// <summary>
    /// Kimlik doğrulama, kayıt ve 3 adımlı şifre kurtarma iş kurallarının sözleşmesi.
    /// Cookie yazma/silme (<c>SignInAsync</c>/<c>SignOutAsync</c>) controller'da kalır; bu servis
    /// veritabanı, şifre politikası, doğrulama kodu ve token işlemlerini koordine eder.
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// Kullanıcı girişini doğrular; başarılıysa cookie oturumu için hazır <see cref="ClaimsPrincipal"/> ve
        /// <see cref="AuthenticationProperties"/> üretir.
        /// </summary>
        Task<GirisSonucu> GirisYapAsync(LoginViewModel model);

        /// <summary>Şifre politikası ve benzersizlik kontrollerini yaparak yeni kullanıcı hesabı oluşturur.</summary>
        Task<KayitSonucu> KayitOlAsync(RegisterViewModel model);

        /// <summary>Şifre kurtarma Adım 1: kullanıcıyı eşleştirir, doğrulama kodu yollar ve <c>KOD</c> token'ı üretir.</summary>
        Task<SifreKurtarmaTalepSonucu> SifreKurtarmaBaslatAsync(SifremiUnuttumTalepViewModel model);

        /// <summary>Şifre kurtarma Adım 2 için taşınan <c>KOD</c> token'ının geçerli olup olmadığını kontrol eder.</summary>
        bool KodTokenGecerliMi(string? token);

        /// <summary>Şifre kurtarma Adım 2: e-posta kodunu doğrular, tüketir ve tek kullanımlık <c>ONAY</c> token'ı üretir.</summary>
        Task<KurtarmaKodDogrulamaSonucu> KurtarmaKoduDogrulaAsync(string? token, string kod);

        /// <summary>Şifre kurtarma Adım 3 için taşınan <c>ONAY</c> token'ının hâlâ geçerli (ve kullanılmamış) olup olmadığını kontrol eder.</summary>
        Task<bool> OnayTokenGecerliMiAsync(string? onayToken);

        /// <summary>Şifre kurtarma Adım 3: onay token'ını ve şifre politikasını denetleyip yeni şifre hash'ini kaydeder.</summary>
        Task<YeniSifreBelirleSonucu> YeniSifreBelirleAsync(YeniSifreBelirleViewModel model);

        /// <summary>Çerez oturumu için standart uygulama claim'lerini içeren <see cref="ClaimsPrincipal"/> oluşturur.</summary>
        ClaimsPrincipal ClaimsPrincipalOlustur(
            int kullaniciId,
            string kullaniciAdi,
            string eposta,
            string rolAdi,
            string adSoyad,
            string isletmeAdi);
    }
}
