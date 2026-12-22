namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Şifre kurtarma adımları arasında (kod doğrulama ve yeni şifre belirleme) taşınan
    /// imzalı/şifreli <c>DataProtection</c> token'larını yöneten servis sözleşmesi.
    /// Token'lar URL'de değil <c>TempData</c> (şifreli çerez) içinde taşınır; onay token'ı mevcut şifre hash'ine
    /// bağlandığı için şifre değiştiği anda tek kullanımlık olarak geçersiz olur.
    /// </summary>
    public interface ISifreKurtarmaTokenService
    {
        /// <summary>Adım 1 -> Adım 2 geçişi için 10 dakika geçerli imzalı <c>KOD</c> token'ı üretir.</summary>
        string KodTokenUret(int kullaniciId);

        /// <summary><c>KOD</c> token'ını doğrular ve içindeki <paramref name="kullaniciId"/> değerini çözer.</summary>
        bool KodTokenCoz(string? token, out int kullaniciId);

        /// <summary>
        /// Adım 2 -> Adım 3 geçişi için 10 dakika geçerli, kullanıcının mevcut şifre hash parmak izine bağlı
        /// tek kullanımlık <c>ONAY</c> token'ı üretir.
        /// </summary>
        Task<string> OnayTokenUretAsync(int kullaniciId);

        /// <summary>
        /// <c>ONAY</c> token'ını çözer ve şifre hash parmak izini doğrular.
        /// Süre dolmuşsa, imza bozuksa veya şifre zaten değişmişse (token kullanılmışsa) <c>null</c> döner.
        /// </summary>
        Task<int?> OnayTokenCozAsync(string? token);
    }
}
