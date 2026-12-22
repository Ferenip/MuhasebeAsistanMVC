using System.ComponentModel.DataAnnotations;

namespace MuhasebeAsistanMVC.ViewModels
{
    // ==================== ADMIN DASHBOARD (ANONİM METRİKLER) ====================
    public class AdminDashboardViewModel
    {
        public int ToplamKullanici { get; set; }
        public int AktifKullanici { get; set; }
        public int PasifKullanici { get; set; }
        public int ToplamKategori { get; set; }
        public int AktifKategori { get; set; }
        public int ToplamIslemAdedi { get; set; }
        public int ToplamAsistanSorgusu { get; set; }

        public List<string> GrafikAylar { get; set; } = new();
        public List<int> GrafikKayitSayilari { get; set; } = new();

        public List<AdminKullaniciSatirViewModel> SonKayitlar { get; set; } = new();
    }

    // ==================== KULLANICI YÖNETİMİ ====================
    public class AdminKullaniciSatirViewModel
    {
        public int KullaniciId { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string IsletmeAdi { get; set; } = string.Empty;
        public string KullaniciAdi { get; set; } = string.Empty;
        public string Eposta { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public string RolAdi { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public DateTime OlusturmaTarihi { get; set; }
    }

    public class AdminKullaniciListeViewModel
    {
        public List<AdminKullaniciSatirViewModel> Kullanicilar { get; set; } = new();
        public string? Arama { get; set; }
        public string? Durum { get; set; }
        public string? Rol { get; set; }
        public string Sirala { get; set; } = "yeni";

        public int Sayfa { get; set; } = 1;
        public int SayfaBoyutu { get; set; } = 10;
        public int ToplamKayit { get; set; }
        public int ToplamSayfa => (int)Math.Ceiling((double)ToplamKayit / SayfaBoyutu);
    }

    public class AdminKullaniciFormViewModel
    {
        public int KullaniciId { get; set; }

        [Display(Name = "Kullanıcı Adı")]
        public string KullaniciAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad Soyad gereklidir.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad Soyad 3-100 karakter olmalıdır.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "İşletme adı gereklidir.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "İşletme adı 2-150 karakter olmalıdır.")]
        [Display(Name = "İşletme Adı")]
        public string IsletmeAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi gereklidir.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [StringLength(120)]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [Required(ErrorMessage = "Rol seçilmelidir.")]
        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir rol seçin.")]
        [Display(Name = "Kullanıcı Rolü")]
        public int RolId { get; set; }

        [Display(Name = "Hesap Aktif Durumda Olsun")]
        public bool AktifMi { get; set; } = true;

        public bool KendiHesabiMi { get; set; }
        public List<SecenekItem> Roller { get; set; } = new();
    }

    // ==================== ORTAK KATEGORİ YÖNETİMİ ====================
    public class AdminKategoriSatirViewModel
    {
        public int KategoriId { get; set; }
        public string KategoriAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public bool AktifMi { get; set; }
        public int KullanimSayisi { get; set; }
    }

    public class AdminKategoriListeViewModel
    {
        public List<AdminKategoriSatirViewModel> Kategoriler { get; set; } = new();
        public string? Arama { get; set; }
        public string? Tur { get; set; }
        public string? Durum { get; set; }

        public int Sayfa { get; set; } = 1;
        public int SayfaBoyutu { get; set; } = 10;
        public int ToplamKayit { get; set; }
        public int ToplamSayfa => (int)Math.Ceiling((double)ToplamKayit / SayfaBoyutu);
    }

    public class AdminKategoriFormViewModel
    {
        public int KategoriId { get; set; }

        [Required(ErrorMessage = "Kategori adı gereklidir.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Kategori adı 2-100 karakter olmalıdır.")]
        [Display(Name = "Kategori Adı")]
        public string KategoriAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kategori türü seçilmelidir.")]
        [Display(Name = "Kategori Türü")]
        public string Tur { get; set; } = "Gider";

        [Display(Name = "Aktif Durumda Olsun")]
        public bool AktifMi { get; set; } = true;
    }
}