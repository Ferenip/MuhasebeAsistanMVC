using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Ödeme hatırlatıcıları sayfasının üstündeki üç özet kartın verilerini taşır.
    /// </summary>
    public sealed record HatirlaticiOzet(
        decimal ToplamBekleyenTutar,
        int GecikenSayisi,
        int YaklasanSayisi);

    /// <summary>
    /// Hatırlatma e-postası gönderilmeyi bekleyen tek bir borç kaydını ve alıcı kullanıcı bilgisini taşır.
    /// <see cref="Services.IBildirimService"/> mail içeriğini bu model üzerinden üretir.
    /// </summary>
    public sealed record MailBekleyenHatirlatici(
        int HatirlaticiId,
        string Baslik,
        decimal Tutar,
        DateTime SonOdemeTarihi,
        string CariAdi,
        string AdSoyad,
        string Eposta);

    /// <summary>
    /// <c>OdemeHatirlaticilar</c> tablosuna erişim sözleşmesi.
    /// Tüm sorgular <c>kullaniciId</c> ile kısıtlanır; bir kullanıcı başkasının hatırlatıcısını göremez veya değiştiremez (IDOR koruması).
    /// </summary>
    public interface IHatirlaticiRepository
    {
        /// <summary>Kullanıcının tüm borçları üzerinden özet kart verilerini (bekleyen toplam tutar, geciken ve yaklaşan adet) hesaplar.</summary>
        Task<HatirlaticiOzet> OzetGetirAsync(int kullaniciId);

        /// <summary>Filtrelenmiş ve sayfalanmış ödeme hatırlatıcısı listesini, toplam kayıt sayısıyla birlikte getirir.</summary>
        Task<(List<HatirlaticiListeSatirViewModel> Satirlar, int ToplamKayit)> ListeGetirAsync(
            int kullaniciId, string? arama, string? durum, string sirala, int sayfa, int sayfaBoyutu);

        /// <summary>Düzenleme formu için tek bir hatırlatıcıyı getirir; yoksa veya kullanıcıya ait değilse <c>null</c> döner.</summary>
        Task<HatirlaticiFormViewModel?> GetirAsync(int hatirlaticiId, int kullaniciId);

        /// <summary>Yeni ödeme hatırlatıcısı ekler (<c>OdendiMi = 0</c>, <c>MailGonderildiMi = 0</c> olarak başlar).</summary>
        Task EkleAsync(int kullaniciId, HatirlaticiFormViewModel model);

        /// <summary>
        /// Hatırlatıcıyı günceller; kayıt kullanıcıya ait değilse <c>false</c> döner.
        /// Ödenmemiş kayıtlarda vade/bildirim günü değişmiş olabileceğinden mail bayrağını sıfırlar.
        /// </summary>
        Task<bool> GuncelleAsync(int kullaniciId, HatirlaticiFormViewModel model);

        /// <summary>Hatırlatıcıyı ödendi (<c>OdendiMi = 1</c>) olarak işaretler; kayıt kullanıcıya ait değilse <c>false</c> döner.</summary>
        Task<bool> OdendiIsaretleAsync(int hatirlaticiId, int kullaniciId);

        /// <summary>Hatırlatıcıyı siler; kayıt kullanıcıya ait değilse <c>false</c> döner.</summary>
        Task<bool> SilAsync(int hatirlaticiId, int kullaniciId);

        /// <summary>
        /// Üst çubuktaki zil rozeti için: ödenmemiş ve bildirim zamanı gelmiş (yaklaşan + geciken) hatırlatıcı sayısını döner.
        /// </summary>
        Task<int> YaklasanBildirimSayisiAsync(int kullaniciId);

        /// <summary>
        /// Ödenmemiş, henüz maili gitmemiş ve bildirim günü gelmiş (veya vadesi geçmiş) hatırlatıcıları kullanıcı e-postasıyla birlikte getirir.
        /// </summary>
        Task<List<MailBekleyenHatirlatici>> MailGonderilecekleriGetirAsync(int kullaniciId);

        /// <summary>E-posta gönderimi başarılı olan hatırlatıcıyı tekrar mail gitmemesi için <c>MailGonderildiMi = 1</c> olarak günceller.</summary>
        Task MailGonderildiIsaretleAsync(int hatirlaticiId, int kullaniciId);
    }
}
