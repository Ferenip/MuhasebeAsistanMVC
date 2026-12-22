using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using MuhasebeAsistanMVC.Repositories;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="ISifreKurtarmaTokenService"/> uygulaması.
    /// ASP.NET Core DataProtection ile 10 dakikalık imzalı/şifreli token'lar üretir ve doğrular.
    /// </summary>
    public class SifreKurtarmaTokenService : ISifreKurtarmaTokenService
    {
        private const string KorumaAmaci = "MuhasebeAsistan.SifreKurtarma.v1";
        private const string TipKod = "KOD";
        private const string TipOnay = "ONAY";
        private const int TokenGecerlilikDakika = 10;

        private readonly IDataProtector _protector;
        private readonly IKullaniciRepository _kullaniciRepo;

        public SifreKurtarmaTokenService(
            IDataProtectionProvider dataProtectionProvider,
            IKullaniciRepository kullaniciRepo)
        {
            _protector = dataProtectionProvider.CreateProtector(KorumaAmaci);
            _kullaniciRepo = kullaniciRepo;
        }

        /// <inheritdoc />
        public string KodTokenUret(int kullaniciId)
            => TokenUret(TipKod, kullaniciId, string.Empty);

        /// <inheritdoc />
        public bool KodTokenCoz(string? token, out int kullaniciId)
            => TokenCoz(token, TipKod, out kullaniciId, out _);

        /// <inheritdoc />
        public async Task<string> OnayTokenUretAsync(int kullaniciId)
        {
            // Token'a mevcut şifre hash'inin parmak izi gömülür: şifre değiştiği anda token otomatik olarak geçersiz olur
            string parmakIzi = await SifreParmakIziAsync(kullaniciId);
            return TokenUret(TipOnay, kullaniciId, parmakIzi);
        }

        /// <inheritdoc />
        public async Task<int?> OnayTokenCozAsync(string? token)
        {
            if (!TokenCoz(token, TipOnay, out int kullaniciId, out string ek))
                return null;

            string guncelParmakIzi = await SifreParmakIziAsync(kullaniciId);
            // Parmak izi zamanlama saldırısına karşı sabit sürede karşılaştırılır
            if (!CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(ek),
                    Encoding.UTF8.GetBytes(guncelParmakIzi)))
                return null;

            return kullaniciId;
        }

        private string TokenUret(string tip, int kullaniciId, string ek)
        {
            string payload = $"{tip}|{kullaniciId}|{DateTime.UtcNow.AddMinutes(TokenGecerlilikDakika).Ticks}|{ek}";
            return _protector.Protect(payload);
        }

        private bool TokenCoz(string? token, string beklenenTip, out int kullaniciId, out string ek)
        {
            kullaniciId = 0;
            ek = string.Empty;
            if (string.IsNullOrWhiteSpace(token))
                return false;

            try
            {
                string cozulmus = _protector.Unprotect(token);
                var parcalar = cozulmus.Split('|');
                if (parcalar.Length != 4 || parcalar[0] != beklenenTip)
                    return false;

                if (!int.TryParse(parcalar[1], out kullaniciId))
                    return false;

                if (!long.TryParse(parcalar[2], out long bitisTicks))
                    return false;

                ek = parcalar[3];
                return DateTime.UtcNow.Ticks <= bitisTicks;
            }
            catch
            {
                // Kurcalanmış, bozuk veya başka anahtarla üretilmiş token sessizce geçersiz sayılır
                return false;
            }
        }

        /// <summary>
        /// Kullanıcının mevcut şifre hash'inin 32 karakterlik SHA-256 parmak izini üretir;
        /// şifre güncellendiğinde bu değer değişeceği için eski onay token'ları tekrar kullanılamaz.
        /// </summary>
        private async Task<string> SifreParmakIziAsync(int kullaniciId)
        {
            string? hash = await _kullaniciRepo.SifreHashGetirAsync(kullaniciId);
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(hash ?? string.Empty));
            return Convert.ToHexString(bytes)[..32];
        }
    }
}
