using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Finans Asistanı'nın sohbet kayıtlarına (<c>AsistanSohbetler</c> ve <c>AsistanGecmisi</c> tabloları) erişim sözleşmesi.
    /// Yalnızca SQL içerir; iş kuralı (başlık üretme, cevap hesaplama vb.) <c>FinansAsistaniService</c> katmanındadır.
    /// Tüm sorgular <c>kullaniciId</c> ile filtrelenir; bir kullanıcı başkasının sohbetini göremez veya silemez (IDOR koruması).
    /// </summary>
    public interface IAsistanRepository
    {
        /// <summary>
        /// Kullanıcının sol paneldeki sohbet listesini (en son konuşulan en üstte) mesaj sayılarıyla birlikte getirir.
        /// </summary>
        Task<List<AsistanSohbetOzetViewModel>> SohbetleriGetirAsync(int kullaniciId);

        /// <summary>
        /// Sohbetin başlığını döner. Sohbet bu kullanıcıya ait değilse veya yoksa <c>null</c> döner;
        /// bu yüzden aynı zamanda "sohbet bana mı ait?" sahiplik kontrolü olarak da kullanılır.
        /// </summary>
        Task<string?> SohbetBasliginiGetirAsync(int kullaniciId, int sohbetId);

        /// <summary>
        /// Seçili sohbetin soru-cevap kayıtlarını eskiden yeniye doğru getirir.
        /// Sohbet kullanıcıya ait değilse boş liste döner.
        /// </summary>
        Task<List<AsistanMesajViewModel>> MesajlariGetirAsync(int kullaniciId, int sohbetId);

        /// <summary>Yeni bir sohbet satırı ekler ve oluşan <c>SohbetId</c> değerini döner.</summary>
        Task<int> YeniSohbetEkleAsync(int kullaniciId, string baslik);

        /// <summary>Mevcut sohbetin "son mesaj tarihi"ni şimdiye çeker (sohbet listede en üste çıkar).</summary>
        Task SohbetTarihiniGuncelleAsync(int kullaniciId, int sohbetId);

        /// <summary>Sohbete bir soru-cevap çifti ekler.</summary>
        Task MesajEkleAsync(int kullaniciId, int sohbetId, string soru, string cevap);

        /// <summary>Tek bir soru-cevap kaydını siler. Kayıt kullanıcıya ait değilse hiçbir şey silinmez ve <c>false</c> döner.</summary>
        Task<bool> MesajSilAsync(int gecmisId, int kullaniciId);

        /// <summary>
        /// Sohbeti ve içindeki tüm mesajları siler. Önce mesajlar, sonra sohbet satırı silinir
        /// (mesajlar sohbete bağlı olduğu için sıra önemlidir). Sohbet silindiyse <c>true</c> döner.
        /// </summary>
        Task<bool> SohbetSilAsync(int sohbetId, int kullaniciId);

        /// <summary>Kullanıcının tüm sohbetlerini ve mesajlarını siler.</summary>
        Task GecmisiTemizleAsync(int kullaniciId);
    }
}
