using MuhasebeAsistanMVC.Common;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Cari hesap (müşteri / tedarikçi) modülünün iş kuralları sözleşmesi.
    /// Controller yalnızca HTTP akışını yönetir; tür doğrulama, ad çakışması ve bağlı kayıt engeli gibi kurallar burada yaşar.
    /// </summary>
    public interface ICariService
    {
        /// <summary>Verilen cari türünün sistemin kabul ettiği değerlerden (<c>Musteri</c> / <c>Tedarikci</c>) biri olup olmadığını kontrol eder.</summary>
        bool TurGecerliMi(string? cariTuru);

        /// <summary>Kullanıcının cari hesaplarını arama, tür filtresi, sıralama ve sayfalama ile birlikte listeler.</summary>
        Task<CariListeViewModel> ListeGetirAsync(int kullaniciId, string? arama, string? tur, string sirala, int sayfa);

        /// <summary>Düzenleme formu için kullanıcının ilgili cari kaydını getirir; bulunamazsa veya başkasına aitse <c>null</c> döner.</summary>
        Task<CariFormViewModel?> FormIcinGetirAsync(int cariId, int kullaniciId);

        /// <summary>
        /// Yeni cari hesap ekler. Tür geçersizse veya aynı isimde başka bir cari varsa ilgili form alanının adıyla birlikte hata döner.
        /// </summary>
        /// <returns>İşlem sonucu ve form alanına bağlanacak hata varsa o alanın adı (<c>HataAlani</c>).</returns>
        Task<(IslemSonucu Sonuc, string? HataAlani)> EkleAsync(int kullaniciId, CariFormViewModel model);

        /// <summary>
        /// Mevcut cari hesabı günceller. Tür/ad doğrulama hatalarında <c>HataAlani</c> dolar; kayıt bulunamazsa genel hata döner.
        /// </summary>
        Task<(IslemSonucu Sonuc, string? HataAlani)> GuncelleAsync(int kullaniciId, CariFormViewModel model);

        /// <summary>
        /// Cari hesabı siler. İlişkisel bütünlük gereği mali hareketi veya ödeme hatırlatıcısı olan cari silinmez.
        /// </summary>
        Task<IslemSonucu> SilAsync(int cariId, int kullaniciId);
    }
}
