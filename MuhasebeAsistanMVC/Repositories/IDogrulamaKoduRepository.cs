namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>Doğrulama sırasında <c>DogrulamaKodlari</c> tablosundan okunan aktif kod kaydı.</summary>
    public sealed record AktifDogrulamaKoduKaydi(
        int KodId,
        string KodHash,
        DateTime BitisTarihi,
        int HataliDenemeSayisi);

    /// <summary>
    /// Tek kullanımlık e-posta doğrulama kodlarının (<c>DogrulamaKodlari</c>) veri erişim sözleşmesi.
    /// Kodlar veritabanında düz metin değil SHA-256 hash olarak saklanır; üretme ve karşılaştırma kuralları
    /// servis katmanındadır.
    /// </summary>
    public interface IDogrulamaKoduRepository
    {
        /// <summary>Spam / bekleme süresi (cooldown) kontrolü için kullanıcının bu amaçla istediği son kodun tarihini getirir.</summary>
        Task<DateTime?> SonOlusturmaTarihiGetirAsync(int kullaniciId, string amac);

        /// <summary>Yeni kod üretilmeden önce aynı kullanıcı ve amaç için kullanılmamış eski kodları geçersiz kılar.</summary>
        Task OncekiKodlariIptalEtAsync(int kullaniciId, string amac);

        /// <summary>Hashlenmiş yeni doğrulama kodunu bitiş tarihiyle birlikte kaydeder.</summary>
        Task EkleAsync(int kullaniciId, string kodHash, string amac, DateTime bitisTarihi);

        /// <summary>
        /// Belirli bir kod kaydını siler.
        /// E-posta gönderimi başarısız olduğunda kullanıcının bekleme süresine takılmaması için çağrılır.
        /// </summary>
        Task SilAsync(int kullaniciId, string amac, string kodHash);

        /// <summary>Kullanıcı ve amaç için kullanılmamış en güncel doğrulama kodunu getirir; yoksa <c>null</c> döner.</summary>
        Task<AktifDogrulamaKoduKaydi?> SonAktifKoduBulAsync(int kullaniciId, string amac);

        /// <summary>Yanlış kod denemesinde ilgili kaydın hatalı deneme sayacını bir artırır.</summary>
        Task HataliDenemeArtirAsync(int kodId);

        /// <summary>Doğrulama kodunu kullanıldı (<c>KullanildiMi = 1</c>) olarak işaretleyip tüketir.</summary>
        Task KoduTuketAsync(int kodId);
    }
}
