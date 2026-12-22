namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Şifre karmaşıklık kuralları ve PBKDF2 + Salt tabanlı şifre hashleme/doğrulama sözleşmesi.
    /// Durum tutmadığı için DI konteynerinde <c>Singleton</c> olarak kaydedilir;
    /// kimlik, profil ve başlangıç verisi (<c>DatabaseInitializer</c>) akışları tarafından kullanılır.
    /// </summary>
    public interface ISifrePolitikasiService
    {
        /// <summary>Verilen düz şifreyi uygulamanın güvenlik politikasına göre denetler ve varsa ihlalleri listeler.</summary>
        (bool GecerliMi, List<string> Hatalar) SifreKontrolEt(string sifre);

        /// <summary>Düz metin şifreyi kullanıcı adıyla ilişkilendirerek güvenli PBKDF2 + Salt hashine dönüştürür.</summary>
        string HashOlustur(string kullaniciAdi, string duzSifre);

        /// <summary>Girilen düz şifrenin veritabanındaki hash ile eşleşip eşleşmediğini doğrular.</summary>
        bool SifreDogrula(string kullaniciAdi, string hashliSifre, string girilenSifre);
    }
}
