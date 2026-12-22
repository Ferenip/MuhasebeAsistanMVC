using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Kategoriler tablosuna KULLANICI tarafından erişim sözleşmesi (yalnızca okuma).
    /// Kategori ekleme/düzenleme yönetici işidir ve ayrı bir repository'de (admin tarafı) durur.
    /// Kategoriler tüm kullanıcılar için ortaktır; bu yüzden sorgularda KullaniciId filtresi yoktur.
    /// </summary>
    public interface IKategoriRepository
    {
        /// <summary>
        /// Açılır listelerde kullanılmak üzere aktif kategorileri getirir (Tür, sonra Ad sırasıyla).
        /// <see cref="SecenekItem.EkBilgi"/> alanında kategorinin türü (Gelir/Gider) taşınır.
        /// </summary>
        Task<List<SecenekItem>> AktifSecenekleriGetirAsync();

        /// <summary>
        /// Kategori mevcut, aktif ve verilen işlem türüyle (Gelir/Gider) aynı türde mi?
        /// Formdan gelen KategoriId'nin geçerlilik kontrolü için kullanılır.
        /// </summary>
        Task<bool> TurIleUyumluVeAktifMiAsync(int kategoriId, string tur);
    }
}
