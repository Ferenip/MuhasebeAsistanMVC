namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// Finans Asistanı analizlerinin kullandığı salt okunur finans sorguları
    /// (<c>FinansalIslemler</c>, <c>OdemeHatirlaticilar</c>, <c>Kategoriler</c>, <c>CariHesaplar</c> tabloları).
    /// Sohbet geçmişi için <see cref="IAsistanRepository"/> kullanılır; bu arayüz yalnızca analiz verisini sağlar.
    /// Tüm sorgular <c>kullaniciId</c> ile sınırlıdır; kullanıcı yalnızca kendi verisi üzerinden analiz görür.
    /// </summary>
    public interface IAsistanVeriRepository
    {
        /// <summary>Bugüne ait gelir/gider toplamlarını ve işlem adetlerini getirir (kayıt yoksa hepsi 0).</summary>
        Task<BugunOzeti> BugunOzetiGetirAsync(int kullaniciId);

        /// <summary><paramref name="ayBasi"/> tarihinden itibaren ve tüm zamanlar için gelir/gider toplamlarını getirir.</summary>
        Task<AyVeTumZamanToplami> AyVeTumZamanToplaminiGetirAsync(int kullaniciId, DateTime ayBasi);

        /// <summary>Ödenmemiş tüm borç hatırlatıcılarının adedini ve toplamını getirir.</summary>
        Task<BorcToplami> OdenmemisBorcToplaminiGetirAsync(int kullaniciId);

        /// <summary>Bu ay ile geçen ayın gelir/gider toplamlarını tek sorguda getirir.</summary>
        Task<AyKarsilastirmaToplami> AyKarsilastirmaToplaminiGetirAsync(int kullaniciId, DateTime buAyBasi, DateTime gecenAyBasi);

        /// <summary>Tüm zamanların toplam gider tutarını getirir (kategori yüzdesi hesabında payda olarak kullanılır).</summary>
        Task<decimal> TumZamanGiderToplaminiGetirAsync(int kullaniciId);

        /// <summary>En çok harcama yapılan ilk 5 gider kategorisini (tutara göre azalan) getirir.</summary>
        Task<List<KategoriTutari>> EnCokHarcananKategorileriGetirAsync(int kullaniciId);

        /// <summary>Ödenmemiş borç hatırlatıcılarını vadeye göre artan sırada getirir.</summary>
        Task<List<OdenmemisBorc>> OdenmemisBorclariGetirAsync(int kullaniciId);

        /// <summary>İşlem hacmi en yüksek ilk 5 cari hesabı getirir (işlemi olmayan cariler de hacim 0 ile dahildir).</summary>
        Task<List<CariHacmi>> EnYuksekHacimliCarileriGetirAsync(int kullaniciId);

        /// <summary>Gelir işlemleri için "bu ay" ve "tüm zamanlar" toplamını getirir.</summary>
        Task<AyVeTumZamanTutari> GelirToplaminiGetirAsync(int kullaniciId, DateTime ayBasi);

        /// <summary>En çok gelir getiren kategoriyi döner; gelir kaydı yoksa <c>null</c>.</summary>
        Task<KategoriTutari?> EnBuyukGelirKategorisiniGetirAsync(int kullaniciId);

        /// <summary>Gider işlemleri için "bu ay" ve "tüm zamanlar" toplamını getirir.</summary>
        Task<AyVeTumZamanTutari> GiderToplaminiGetirAsync(int kullaniciId, DateTime ayBasi);

        /// <summary>Tek seferdeki en büyük gideri (kategori adı ve tutarıyla) döner; gider yoksa <c>null</c>.</summary>
        Task<KategoriTutari?> EnBuyukTekGideriGetirAsync(int kullaniciId);

        /// <summary><paramref name="ayBasi"/> tarihinden itibaren toplam gelir ve gideri getirir.</summary>
        Task<AylikGelirGider> AylikGelirGiderGetirAsync(int kullaniciId, DateTime ayBasi);

        /// <summary>Vadesi bugünden önce olan ödenmemiş borçların adedini ve toplamını getirir.</summary>
        Task<BorcToplami> GecikenBorcToplaminiGetirAsync(int kullaniciId);

        /// <summary><paramref name="ayBasi"/> tarihinden itibaren en yüksek harcamalı gider kategorisini döner; yoksa <c>null</c>.</summary>
        Task<KategoriTutari?> AyinBaskinGiderKategorisiniGetirAsync(int kullaniciId, DateTime ayBasi);
    }
}
