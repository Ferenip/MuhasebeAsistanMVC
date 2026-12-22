using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Tüm işletmelerin ortak kullandığı kategorilerin (Kategoriler tablosu) yönetici tarafındaki veri erişim sözleşmesi.
    /// Kategoriler kullanıcıya özel olmadığı için sahiplik filtresi yoktur; yetki controller'daki Admin rolüyle sağlanır.
    /// </summary>
    public interface IAdminKategoriRepository
    {
        /// <summary>
        /// Filtrelenmiş ve sayfalanmış kategori listesini, her kategorinin mali işlemlerde kaç kez
        /// kullanıldığıyla (<c>KullanimSayisi</c>) ve toplam kayıt sayısıyla birlikte getirir.
        /// </summary>
        /// <param name="arama">Kategori adında aranacak metin (boşsa uygulanmaz).</param>
        /// <param name="tur">"Gelir" veya "Gider"; başka değer filtre uygulamaz.</param>
        /// <param name="durum">"Aktif" veya "Pasif"; başka değer filtre uygulamaz.</param>
        /// <param name="sayfa">1 tabanlı sayfa numarası.</param>
        /// <param name="sayfaBoyutu">Sayfa başına kayıt sayısı.</param>
        Task<(List<AdminKategoriSatirViewModel> Satirlar, int ToplamKayit)> ListeGetirAsync(
            string? arama, string? tur, string? durum, int sayfa, int sayfaBoyutu);

        /// <summary>Tek bir kategoriyi form modeli olarak getirir; yoksa <c>null</c> döner.</summary>
        Task<AdminKategoriFormViewModel?> GetirAsync(int kategoriId);

        /// <summary>Yeni kategori ekler.</summary>
        Task EkleAsync(string kategoriAdi, string tur, bool aktifMi);

        /// <summary>Kategoriyi günceller; etkilenen satır sayısını döner (0 ise kategori bulunamamıştır).</summary>
        Task<int> GuncelleAsync(int kategoriId, string kategoriAdi, string tur, bool aktifMi);

        /// <summary>Kategorinin aktif/pasif durumunu tersine çevirir; etkilenen satır sayısını döner.</summary>
        Task<int> DurumDegistirAsync(int kategoriId);

        /// <summary>Kategoriyi siler; silinen satır sayısını döner. Kullanım kontrolü servisin sorumluluğundadır.</summary>
        Task<int> SilAsync(int kategoriId);

        /// <summary>
        /// Aynı türde aynı adlı başka bir kategori var mı?
        /// </summary>
        /// <param name="haricKategoriId">Güncelleme sırasında kategorinin kendisini çakışma saymamak için dışarıda bırakılacak Id; ekleme için <c>null</c>.</param>
        Task<bool> AdCakismasiVarMiAsync(string kategoriAdi, string tur, int? haricKategoriId);

        /// <summary>Kategorinin mali işlemlerde kaç kez kullanıldığını döner.</summary>
        Task<int> KullanimSayisiGetirAsync(int kategoriId);
    }
}
