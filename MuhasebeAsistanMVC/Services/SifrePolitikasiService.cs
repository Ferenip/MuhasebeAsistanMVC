using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="ISifrePolitikasiService"/> uygulaması.
    /// ASP.NET Core Identity'nin <see cref="PasswordHasher{TUser}"/> bileşenini (PBKDF2-HMAC-SHA512 + rastgele salt)
    /// kullanır ve Türkçe karakterleri de kapsayan şifre karmaşıklık kurallarını uygular.
    /// </summary>
    public class SifrePolitikasiService : ISifrePolitikasiService
    {
        // PasswordHasher iş parçacığı güvenlidir (stateless); tek örnek (Singleton) olarak güvenle paylaşılabilir
        private readonly PasswordHasher<string> _passwordHasher = new();

        /// <inheritdoc />
        public (bool GecerliMi, List<string> Hatalar) SifreKontrolEt(string sifre)
        {
            var hatalar = new List<string>();

            if (string.IsNullOrEmpty(sifre))
            {
                hatalar.Add("Şifre alanı boş bırakılamaz.");
                return (false, hatalar);
            }

            if (sifre.Length < 8)
                hatalar.Add("Şifre en az 8 karakter olmalıdır.");

            if (char.IsDigit(sifre[0]))
                hatalar.Add("Şifre rakam ile başlayamaz.");

            if (!Regex.IsMatch(sifre, "[A-ZÇĞİÖŞÜ]"))
                hatalar.Add("Şifre en az 1 büyük harf içermelidir.");

            if (!Regex.IsMatch(sifre, "[a-zçğıöşü]"))
                hatalar.Add("Şifre en az 1 küçük harf içermelidir.");

            if (!Regex.IsMatch(sifre, "[0-9]"))
                hatalar.Add("Şifre en az 1 rakam içermelidir.");

            if (!Regex.IsMatch(sifre, @"[^a-zA-Z0-9çğıöşüÇĞİÖŞÜ\s]"))
                hatalar.Add("Şifre en az 1 özel karakter (!, @, #, _, - vb.) içermelidir.");

            return (hatalar.Count == 0, hatalar);
        }

        /// <inheritdoc />
        public string HashOlustur(string kullaniciAdi, string duzSifre)
        {
            return _passwordHasher.HashPassword(kullaniciAdi, duzSifre);
        }

        /// <inheritdoc />
        public bool SifreDogrula(string kullaniciAdi, string hashliSifre, string girilenSifre)
        {
            // Henüz açılışta hashlenmemiş demo/yer tutucu kayıtlarla giriş yapılmasını engelle
            if (string.IsNullOrWhiteSpace(hashliSifre) || hashliSifre == "PENDING_HASH")
                return false;

            var sonuc = _passwordHasher.VerifyHashedPassword(kullaniciAdi, hashliSifre, girilenSifre);
            return sonuc == PasswordVerificationResult.Success
                || sonuc == PasswordVerificationResult.SuccessRehashNeeded;
        }
    }
}
