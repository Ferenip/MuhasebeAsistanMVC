namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Tek kullanımlık 6 haneli e-posta doğrulama kodlarının üretimi, gönderimi ve doğrulanması sözleşmesi.
    /// Şifre kurtarma (<c>SifreKurtarma</c>) ve profil içi şifre değiştirme (<c>SifreDegistirme</c>) akışları tarafından kullanılır.
    /// </summary>
    public interface IDogrulamaKoduService
    {
        /// <summary>
        /// Bekleme süresi (cooldown) kontrolünü yapar, önceki aktif kodları iptal eder,
        /// kriptografik rastgele 6 haneli yeni kod üretip SHA-256 hash olarak kaydeder ve kullanıcıya e-postayla gönderir.
        /// </summary>
        Task<(bool Basarili, string Mesaj)> KodOlusturVeGonderAsync(int kullaniciId, string aliciEposta, string adSoyad, string amac);

        /// <summary>
        /// Kullanıcının girdiği kodu süre, deneme limiti ve sabit zamanlı hash karşılaştırmasıyla doğrular;
        /// geçerliyse kodu tek kullanımlık olarak tüketir.
        /// </summary>
        Task<(bool Gecerli, string Mesaj)> KoduDogrulaVeTuketAsync(int kullaniciId, string girilenKod, string amac);
    }
}
