using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Yönetim panelindeki sistem dashboard'unun ihtiyaç duyduğu sayıları ve kısa listeleri okuyan sözleşme.
    /// Yalnızca anonim/toplu metrikler çekilir; kullanıcıların tutarları veya içerikleri okunmaz.
    /// <see cref="Services.IAdminService"/> tarafından kullanılır.
    /// </summary>
    public interface IAdminDashboardRepository
    {
        /// <summary>
        /// Normal işletme hesaplarının (rolü "Kullanici" olanlar; yöneticiler hariç) toplam, aktif ve pasif sayısını döner.
        /// </summary>
        Task<(int Toplam, int Aktif, int Pasif)> KullaniciSayilariGetirAsync();

        /// <summary>Ortak kategorilerin toplam ve aktif sayısını döner.</summary>
        Task<(int Toplam, int Aktif)> KategoriSayilariGetirAsync();

        /// <summary>Sistemdeki toplam mali işlem adedini döner (tutar veya içerik çekilmez).</summary>
        Task<int> ToplamIslemAdediGetirAsync();

        /// <summary>Asistana sorulan toplam soru adedini döner (soru/cevap metni çekilmez).</summary>
        Task<int> ToplamAsistanSorgusuGetirAsync();

        /// <summary>
        /// <paramref name="baslangic"/> tarihinden itibaren kayıt olan işletmelerin ay bazında sayısını döner.
        /// Kayıt olunmayan aylar sözlükte yer almaz; boşlukları doldurmak servisin işidir.
        /// </summary>
        Task<Dictionary<(int Yil, int Ay), int>> AylikKayitSayilariGetirAsync(DateTime baslangic);

        /// <summary>En son kayıt olan işletmelerden (yeniden eskiye) en fazla <paramref name="adet"/> tanesini döner.</summary>
        Task<List<AdminKullaniciSatirViewModel>> SonKayitlarGetirAsync(int adet);
    }
}
