using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Cari hesap (müşteri / tedarikçi) tablosuna erişim sözleşmesi.
    /// Tüm sorgular <c>kullaniciId</c> ile filtrelenir; bir kullanıcı başkasının carisini göremez veya değiştiremez (IDOR koruması).
    /// </summary>
    public interface ICariRepository
    {
        /// <summary>Filtrelenmiş ve sayfalanmış cari listesini, toplam kayıt sayısıyla birlikte getirir.</summary>
        Task<(List<CariListeSatirViewModel> Satirlar, int ToplamKayit)> ListeGetirAsync(
            int kullaniciId, string? arama, string? tur, string sirala, int sayfa, int sayfaBoyutu);

        /// <summary>Tek bir cariyi form modeli olarak getirir; kullanıcıya ait değilse veya yoksa <c>null</c> döner.</summary>
        Task<CariFormViewModel?> GetirAsync(int cariId, int kullaniciId);

        /// <summary>Aynı isimde başka bir cari var mı? Düzenlemede kendi kaydını saymamak için <paramref name="haricCariId"/> verilir.</summary>
        Task<bool> AdVarMiAsync(int kullaniciId, string cariAdi, int? haricCariId = null);

        /// <summary>Yeni cari ekler.</summary>
        Task EkleAsync(int kullaniciId, CariFormViewModel model);

        /// <summary>Cariyi günceller; kayıt kullanıcıya ait değilse <c>false</c> döner.</summary>
        Task<bool> GuncelleAsync(int kullaniciId, CariFormViewModel model);

        /// <summary>Cariye bağlı mali hareket veya ödeme hatırlatıcısı var mı? (varsa silinemez)</summary>
        Task<bool> BagliKayitVarMiAsync(int cariId, int kullaniciId);

        /// <summary>Cariyi siler; kayıt kullanıcıya ait değilse <c>false</c> döner.</summary>
        Task<bool> SilAsync(int cariId, int kullaniciId);

        /// <summary>Açılır listelerde (select) kullanılmak üzere kullanıcının tüm carilerini getirir.</summary>
        Task<List<SecenekItem>> SecenekleriGetirAsync(int kullaniciId);

        /// <summary>Verilen cari gerçekten bu kullanıcıya mı ait? Formdan gelen CariId'nin sahtelik kontrolü için kullanılır.</summary>
        Task<bool> KullaniciyaAitMiAsync(int cariId, int kullaniciId);
    }
}

