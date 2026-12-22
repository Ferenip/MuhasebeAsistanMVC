using System.ComponentModel.DataAnnotations;

namespace MuhasebeAsistanMVC.ViewModels
{
    // ==================== ÖDEME HATIRLATICILARI ====================
    public class HatirlaticiListeSatirViewModel
    {
        public int HatirlaticiId { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public string? CariAdi { get; set; }
        public decimal Tutar { get; set; }
        public DateTime SonOdemeTarihi { get; set; }
        public int KacGunOnceBildir { get; set; }
        public bool OdendiMi { get; set; }
        public bool MailGonderildiMi { get; set; }
        public string? Aciklama { get; set; }

        public int KalanGun => (SonOdemeTarihi.Date - DateTime.Today).Days;
        public bool BildirimZamaniGeldiMi => !OdendiMi && KalanGun <= KacGunOnceBildir;
    }

    public class HatirlaticiListeViewModel
    {
        public List<HatirlaticiListeSatirViewModel> Hatirlaticilar { get; set; } = new();
        public string? Arama { get; set; }
        public string? Durum { get; set; }
        public string Sirala { get; set; } = "vade_asc";

        public decimal ToplamBekleyenTutar { get; set; }
        public int GecikenSayisi { get; set; }
        public int YaklasanSayisi { get; set; }

        public int Sayfa { get; set; } = 1;
        public int SayfaBoyutu { get; set; } = 10;
        public int ToplamKayit { get; set; }
        public int ToplamSayfa => (int)Math.Ceiling((double)ToplamKayit / SayfaBoyutu);
    }

    public class HatirlaticiFormViewModel
    {
        public int HatirlaticiId { get; set; }

        [Required(ErrorMessage = "Borç başlığı gereklidir.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "Başlık 2-150 karakter olmalıdır.")]
        [Display(Name = "Ödeme / Borç Başlığı")]
        public string Baslik { get; set; } = string.Empty;

        [Display(Name = "Cari Hesap (Opsiyonel)")]
        public int? CariId { get; set; }

        [Required(ErrorMessage = "Ödenecek tutar gereklidir.")]
        [Range(0.01, 999999999.99, ErrorMessage = "Tutar 0'dan büyük olmalıdır.")]
        [Display(Name = "Ödenecek Tutar (TL)")]
        public decimal Tutar { get; set; }

        [Required(ErrorMessage = "Son ödeme tarihi gereklidir.")]
        [DataType(DataType.Date)]
        [Display(Name = "Son Ödeme Tarihi")]
        public DateTime SonOdemeTarihi { get; set; } = DateTime.Today.AddDays(7);

        [Required(ErrorMessage = "Bildirim gün sayısı gereklidir.")]
        [Range(0, 30, ErrorMessage = "0 ile 30 gün arasında bir değer girin.")]
        [Display(Name = "Kaç Gün Önce Mail Bildirimi Gitsin?")]
        public int KacGunOnceBildir { get; set; } = 3;

        [StringLength(300)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        public List<SecenekItem> Cariler { get; set; } = new();
    }

    // ==================== PROFİL, KAZANÇ PERFORMANSI & GÜVENLİK ====================
    public class DonemKazancSatirViewModel
    {
        public string Etiket { get; set; } = string.Empty;
        public decimal Gelir { get; set; }
        public decimal Gider { get; set; }
        public decimal NetKar => Gelir - Gider;
    }

    public class ProfilBilgiViewModel
    {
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
        [Display(Name = "Kayıtlı E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası gereklidir.")]
        [StringLength(20, MinimumLength = 10, ErrorMessage = "Geçerli bir telefon numarası girin.")]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        public DateTime OlusturmaTarihi { get; set; }
    }

    public class ProfilSifreDegistirViewModel
    {
        [Required(ErrorMessage = "E-postanıza gelen 6 haneli doğrulama kodunu girin.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Doğrulama kodu 6 haneli olmalıdır.")]
        [Display(Name = "E-posta Doğrulama Kodu")]
        public string DogrulamaKodu { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni şifre gereklidir.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre")]
        public string YeniSifre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni şifre onayı gereklidir.")]
        [DataType(DataType.Password)]
        [Compare("YeniSifre", ErrorMessage = "Yeni şifreler eşleşmiyor.")]
        [Display(Name = "Yeni Şifre Onay")]
        public string YeniSifreOnay { get; set; } = string.Empty;
    }

    public class ProfilSifreSayfaViewModel
    {
        public string MaskeliEposta { get; set; } = string.Empty;
        public ProfilSifreDegistirViewModel Sifre { get; set; } = new();
    }

    /// <summary>
    /// Hesabı kalıcı olarak silme ekranının formu: güvenlik için mevcut şifre ve açık onay kutusu ister.
    /// </summary>
    public class ProfilHesapSilViewModel
    {
        [Required(ErrorMessage = "İşlemi doğrulamak için mevcut şifrenizi girin.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mevcut Şifreniz")]
        public string MevcutSifre { get; set; } = string.Empty;

        [Display(Name = "Hesabımın ve tüm kayıtlı verilerimin kalıcı olarak silineceğini onaylıyorum.")]
        public bool Onayliyorum { get; set; }
    }

    public class ProfilSayfaViewModel
    {
        public ProfilBilgiViewModel Bilgi { get; set; } = new();
        public string MaskeliEposta { get; set; } = string.Empty;
        public bool GuvenlikPaneliAcik { get; set; }

        // Güncel Kazanç Özet Kartları
        public decimal BugunGelir { get; set; }
        public decimal BugunGider { get; set; }
        public decimal BugunNet => BugunGelir - BugunGider;

        public decimal BuHaftaGelir { get; set; }
        public decimal BuHaftaGider { get; set; }
        public decimal BuHaftaNet => BuHaftaGelir - BuHaftaGider;

        public decimal BuAyGelir { get; set; }
        public decimal BuAyGider { get; set; }
        public decimal BuAyNet => BuAyGelir - BuAyGider;

        public decimal ToplamGelir { get; set; }
        public decimal ToplamGider { get; set; }
        public decimal MevcutNetKazanc => ToplamGelir - ToplamGider;
        public int ToplamIslemSayisi { get; set; }

        // Günlük / Haftalık / Aylık Grafik ve Tablo Serileri
        public List<DonemKazancSatirViewModel> GunlukSeri { get; set; } = new();
        public List<DonemKazancSatirViewModel> HaftalikSeri { get; set; } = new();
        public List<DonemKazancSatirViewModel> AylikSeri { get; set; } = new();
    }
}