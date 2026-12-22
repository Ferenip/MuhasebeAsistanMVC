namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>Giriş doğrulaması sırasında kullanıcı ve rol tablosundan okunan alanlar.</summary>
    public sealed record KullaniciGirisKaydi(
        int KullaniciId,
        string AdSoyad,
        string IsletmeAdi,
        string KullaniciAdi,
        string Eposta,
        string SifreHash,
        bool AktifMi,
        string RolAdi);

    /// <summary>Şifre kurtarma talebinde hesap eşleştirmesi için okunan alanlar.</summary>
    public sealed record KullaniciKurtarmaKaydi(
        int KullaniciId,
        string AdSoyad,
        string Eposta,
        bool AktifMi);

    /// <summary>Doğrulama e-postası gönderimi için kullanıcının ad ve e-posta bilgisi.</summary>
    public sealed record KullaniciIletisimKaydi(
        string AdSoyad,
        string Eposta);

    /// <summary>Yeni kullanıcı kaydı eklenirken repository'ye iletilen alanlar.</summary>
    public sealed record YeniKullaniciKaydi(
        int RolId,
        string AdSoyad,
        string IsletmeAdi,
        string KullaniciAdi,
        string Eposta,
        string Telefon,
        string SifreHash);

    /// <summary>
    /// <c>Kullanicilar</c> ve <c>Roller</c> tablolarına veri erişim sözleşmesi.
    /// Kimlik doğrulama, kayıt, şifre kurtarma, profil güncelleme ve anlık oturum iptali (<see cref="AktifMiAsync"/>)
    /// bu arayüz üzerinden yürütülür.
    /// </summary>
    public interface IKullaniciRepository
    {
        /// <summary>
        /// Verilen kullanıcının hâlâ aktif olup olmadığını kontrol eder.
        /// Çerez doğrulama olayında (anlık oturum iptali) her kimlikli istekte çağrılır.
        /// </summary>
        Task<bool> AktifMiAsync(int kullaniciId);

        /// <summary>Kullanıcı adı veya e-posta adresiyle giriş için kullanıcı kaydını rol adıyla birlikte getirir.</summary>
        Task<KullaniciGirisKaydi?> GirisIcinBulAsync(string kullaniciAdiVeyaEposta);

        /// <summary>Verilen kullanıcı adının başka bir hesapta kayıtlı olup olmadığını döner.</summary>
        Task<bool> KullaniciAdiVarMiAsync(string kullaniciAdi);

        /// <summary>
        /// Verilen e-postanın başka bir hesapta kayıtlı olup olmadığını döner.
        /// Profil güncellemede kendi kaydını hariç tutmak için <paramref name="haricKullaniciId"/> verilir.
        /// </summary>
        Task<bool> EpostaVarMiAsync(string eposta, int? haricKullaniciId = null);

        /// <summary>Rol adına göre <c>Roller</c> tablosundan <c>RolId</c> getirir; tanım yoksa <c>null</c> döner.</summary>
        Task<int?> RolIdGetirAsync(string rolAdi);

        /// <summary>Yeni aktif kullanıcı kaydını veritabanına ekler.</summary>
        Task EkleAsync(YeniKullaniciKaydi kayit);

        /// <summary>Şifre kurtarma adımı için kullanıcı adı ve e-posta ikilisiyle eşleşen hesabı bulur.</summary>
        Task<KullaniciKurtarmaKaydi?> KurtarmaIcinBulAsync(string kullaniciAdi, string eposta);

        /// <summary>Verilen id'ye ait kullanıcı adını döner; kullanıcı yoksa <c>null</c> döner.</summary>
        Task<string?> KullaniciAdiGetirAsync(int kullaniciId);

        /// <summary>Verilen kullanıcının mevcut şifre hash değerini okur (tek kullanımlık onay token parmak izi için).</summary>
        Task<string?> SifreHashGetirAsync(int kullaniciId);

        /// <summary>Kullanıcının şifre hash değerini günceller.</summary>
        Task SifreHashGuncelleAsync(int kullaniciId, string yeniHash);

        /// <summary>Aktif kullanıcının doğrulama maili gönderimi için ad-soyad ve e-posta bilgisini getirir.</summary>
        Task<KullaniciIletisimKaydi?> AktifIletisimBilgisiGetirAsync(int kullaniciId);

        /// <summary>Kullanıcının kayıtlı e-posta adresini döner; kayıt bulunamazsa <c>null</c> döner.</summary>
        Task<string?> EpostaGetirAsync(int kullaniciId);

        /// <summary>Kullanıcının profil iletişim ve işletme bilgilerini günceller.</summary>
        Task ProfilBilgileriniGuncelleAsync(int kullaniciId, string adSoyad, string isletmeAdi, string eposta, string telefon);

        /// <summary>
        /// Kullanıcı hesabını ve ona bağlı tüm alt tablo kayıtlarını (asistan geçmişi/sohbetleri, doğrulama kodları,
        /// ödeme hatırlatıcıları, mali hareketler, cari hesaplar) tek bir veritabanı işlemi (transaction) içinde,
        /// yabancı anahtar (FK) sırasına uygun olarak kalıcı biçimde siler.
        /// </summary>
        Task<bool> HesabiVeVerileriniSilAsync(int kullaniciId);
    }
}
