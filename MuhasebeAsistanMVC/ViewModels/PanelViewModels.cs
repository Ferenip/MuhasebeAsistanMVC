using System.ComponentModel.DataAnnotations;

namespace MuhasebeAsistanMVC.ViewModels
{
    // ==================== DASHBOARD ====================
    public class DashboardViewModel
    {
        public decimal BuAyGelir { get; set; }
        public decimal BuAyGider { get; set; }
        public decimal BuAyNetKar => BuAyGelir - BuAyGider;
        public decimal ToplamOdenmemisBorc { get; set; }
        public int AcilBorcSayisi { get; set; }

        public List<string> GrafikAylar { get; set; } = new();
        public List<decimal> GrafikGelirler { get; set; } = new();
        public List<decimal> GrafikGiderler { get; set; } = new();

        public List<IslemListeSatirViewModel> SonIslemler { get; set; } = new();
        public List<YaklasanBorcOzetViewModel> YaklasanBorclar { get; set; } = new();
    }

    public class YaklasanBorcOzetViewModel
    {
        public int HatirlaticiId { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public string? CariAdi { get; set; }
        public decimal Tutar { get; set; }
        public DateTime SonOdemeTarihi { get; set; }
        public int KacGunOnceBildir { get; set; }
        public int KalanGun => (SonOdemeTarihi.Date - DateTime.Today).Days;
    }

    // ==================== CARİ HESAPLAR ====================
    public class CariListeSatirViewModel
    {
        public int CariId { get; set; }
        public string CariAdi { get; set; } = string.Empty;
        public string CariTuru { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? Eposta { get; set; }
        public int IslemSayisi { get; set; }
        public decimal ToplamIslemTutari { get; set; }
    }

    public class CariListeViewModel
    {
        public List<CariListeSatirViewModel> Cariler { get; set; } = new();
        public string? Arama { get; set; }
        public string? Tur { get; set; }
        public string Sirala { get; set; } = "ad_asc";
        public int Sayfa { get; set; } = 1;
        public int SayfaBoyutu { get; set; } = 10;
        public int ToplamKayit { get; set; }
        public int ToplamSayfa => (int)Math.Ceiling((double)ToplamKayit / SayfaBoyutu);
    }

    public class CariFormViewModel
    {
        public int CariId { get; set; }

        [Required(ErrorMessage = "Cari adı gereklidir.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "Cari adı 2-150 karakter olmalıdır.")]
        [Display(Name = "Cari / Firma Adı")]
        public string CariAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Cari türü seçilmelidir.")]
        [Display(Name = "Cari Türü")]
        public string CariTuru { get; set; } = "Musteri";

        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [StringLength(120)]
        [Display(Name = "E-posta")]
        public string? Eposta { get; set; }

        [StringLength(300)]
        [Display(Name = "Adres")]
        public string? Adres { get; set; }
    }

    // ==================== MALİ HAREKETLER (FİNANSAL İŞLEMLER) ====================
    public class IslemListeSatirViewModel
    {
        public int IslemId { get; set; }
        public DateTime IslemTarihi { get; set; }
        public string IslemTuru { get; set; } = string.Empty;
        public string KategoriAdi { get; set; } = string.Empty;
        public string? CariAdi { get; set; }
        public decimal Tutar { get; set; }
        public string? FaturaNo { get; set; }
        public string? Aciklama { get; set; }
    }

    public class SecenekItem
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? EkBilgi { get; set; }
    }

    public class IslemListeViewModel
    {
        public List<IslemListeSatirViewModel> Islemler { get; set; } = new();
        public List<SecenekItem> Kategoriler { get; set; } = new();

        public string? Arama { get; set; }
        public string? Tur { get; set; }
        public int? KategoriId { get; set; }
        public DateTime? BaslangicTarihi { get; set; }
        public DateTime? BitisTarihi { get; set; }
        public string Sirala { get; set; } = "tarih_desc";

        public decimal FiltreliToplamGelir { get; set; }
        public decimal FiltreliToplamGider { get; set; }

        public int Sayfa { get; set; } = 1;
        public int SayfaBoyutu { get; set; } = 10;
        public int ToplamKayit { get; set; }
        public int ToplamSayfa => (int)Math.Ceiling((double)ToplamKayit / SayfaBoyutu);
    }

    public class IslemFormViewModel
    {
        public int IslemId { get; set; }

        [Required(ErrorMessage = "İşlem türü seçilmelidir.")]
        [Display(Name = "İşlem Türü")]
        public string IslemTuru { get; set; } = "Gider";

        [Required(ErrorMessage = "Kategori seçilmelidir.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir kategori seçin.")]
        [Display(Name = "Kategori")]
        public int KategoriId { get; set; }

        [Display(Name = "Cari Hesap (Opsiyonel)")]
        public int? CariId { get; set; }

        [Required(ErrorMessage = "Tutar gereklidir.")]
        [Range(0.01, 999999999.99, ErrorMessage = "Tutar 0'dan büyük olmalıdır.")]
        [Display(Name = "Tutar (TL)")]
        public decimal Tutar { get; set; }

        [Required(ErrorMessage = "İşlem tarihi gereklidir.")]
        [DataType(DataType.Date)]
        [Display(Name = "İşlem Tarihi")]
        public DateTime IslemTarihi { get; set; } = DateTime.Today;

        [StringLength(50)]
        [Display(Name = "Fatura / Belge No")]
        public string? FaturaNo { get; set; }

        [StringLength(300)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        public List<SecenekItem> Kategoriler { get; set; } = new();
        public List<SecenekItem> Cariler { get; set; } = new();
    }
}