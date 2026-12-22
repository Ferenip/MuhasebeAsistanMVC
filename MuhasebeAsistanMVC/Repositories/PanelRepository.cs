using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IPanelRepository"/> uygulaması. Dashboard ekranının ihtiyaç duyduğu okuma sorgularını çalıştırır.
    /// </summary>
    public class PanelRepository : IPanelRepository
    {
        private readonly IDbHelper _db;

        public PanelRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public Task<(decimal Gelir, decimal Gider)> BuAyOzetiniGetirAsync(int kullaniciId, DateTime ayBasi)
        {
            // Ay başından itibaren gelir ve gider tutarlarını tek sorguda özetler.
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0)
                FROM FinansalIslemler
                WHERE KullaniciId = @KullaniciId AND IslemTarihi >= @AyBasi";

            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => (Gelir: r.GetDecimal(0), Gider: r.GetDecimal(1)),
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@AyBasi", ayBasi));
        }

        /// <inheritdoc />
        public Task<(decimal ToplamOdenmemisBorc, int AcilBorcSayisi)> BorcOzetiniGetirAsync(int kullaniciId)
        {
            // Ödenmemiş tüm borçların toplamını ve bildirim eşiğine girmiş (veya vadesi geçmiş) borç adedini hesaplar.
            const string sql = @"
                SELECT
                    ISNULL(SUM(Tutar), 0),
                    ISNULL(SUM(CASE WHEN CAST(GETDATE() AS DATE) >= DATEADD(DAY, -KacGunOnceBildir, SonOdemeTarihi) THEN 1 ELSE 0 END), 0)
                FROM OdemeHatirlaticilar
                WHERE KullaniciId = @KullaniciId AND OdendiMi = 0";

            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => (ToplamOdenmemisBorc: r.GetDecimal(0), AcilBorcSayisi: r.GetInt32(1)),
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<Dictionary<(int Yil, int Ay), (decimal Gelir, decimal Gider)>> AylikGrafikVerisiniGetirAsync(
            int kullaniciId, DateTime baslangicTarihi)
        {
            // Son 6 aylık grafik için işlemleri yıl/ay bazında gruplayıp gelir ve gider toplamlarını çıkarır.
            const string sql = @"
                SELECT YEAR(IslemTarihi), MONTH(IslemTarihi),
                       ISNULL(SUM(CASE WHEN IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                       ISNULL(SUM(CASE WHEN IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0)
                FROM FinansalIslemler
                WHERE KullaniciId = @KullaniciId AND IslemTarihi >= @Baslangic
                GROUP BY YEAR(IslemTarihi), MONTH(IslemTarihi)";

            var satirlar = await _db.QueryAsync(
                sql,
                r => (Yil: r.GetInt32(0), Ay: r.GetInt32(1), Gelir: r.GetDecimal(2), Gider: r.GetDecimal(3)),
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@Baslangic", baslangicTarihi));

            var aylikVeri = new Dictionary<(int Yil, int Ay), (decimal Gelir, decimal Gider)>(satirlar.Count);
            foreach (var s in satirlar)
                aylikVeri[(s.Yil, s.Ay)] = (s.Gelir, s.Gider);

            return aylikVeri;
        }

        /// <inheritdoc />
        public Task<List<IslemListeSatirViewModel>> SonIslemleriGetirAsync(int kullaniciId)
        {
            // Kullanıcının tarih ve ID sırasına göre en son 5 mali hareketini getirir.
            // Kolon sırası IslemRepository.SatirOlustur ile birebir aynıdır; eşleme mantığı tek yerde tutulur.
            const string sql = @"
                SELECT TOP 5 f.IslemId, f.IslemTarihi, f.IslemTuru, k.KategoriAdi, c.CariAdi, f.Tutar, f.FaturaNo, f.Aciklama
                FROM FinansalIslemler f
                INNER JOIN Kategoriler k ON f.KategoriId = k.KategoriId
                LEFT JOIN CariHesaplar c ON f.CariId = c.CariId
                WHERE f.KullaniciId = @KullaniciId
                ORDER BY f.IslemTarihi DESC, f.IslemId DESC";

            return _db.QueryAsync(
                sql,
                IslemRepository.SatirOlustur,
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public Task<List<YaklasanBorcOzetViewModel>> YaklasanBorclariGetirAsync(int kullaniciId)
        {
            // Vadesi en yakın (veya en çok gecikmiş) 5 ödenmemiş borç hatırlatıcısını getirir.
            const string sql = @"
                SELECT TOP 5 h.HatirlaticiId, h.Baslik, c.CariAdi, h.Tutar, h.SonOdemeTarihi, h.KacGunOnceBildir
                FROM OdemeHatirlaticilar h
                LEFT JOIN CariHesaplar c ON h.CariId = c.CariId
                WHERE h.KullaniciId = @KullaniciId AND h.OdendiMi = 0
                ORDER BY h.SonOdemeTarihi ASC";

            return _db.QueryAsync(
                sql,
                r => new YaklasanBorcOzetViewModel
                {
                    HatirlaticiId = r.GetInt32(0),
                    Baslik = r.GetString(1),
                    CariAdi = r.GetStringOrNull(2),
                    Tutar = r.GetDecimal(3),
                    SonOdemeTarihi = r.GetDateTime(4),
                    KacGunOnceBildir = r.GetInt32(5)
                },
                new SqlParameter("@KullaniciId", kullaniciId));
        }
    }
}
