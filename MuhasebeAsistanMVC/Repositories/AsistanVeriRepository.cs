using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IAsistanVeriRepository"/> uygulaması: asistan analizlerinin ihtiyaç duyduğu özet finans sorguları.
    /// Her metot tek bir sorgu çalıştırır; hesaplama ve metinleştirme analiz sınıflarının işidir.
    /// </summary>
    public class AsistanVeriRepository : IAsistanVeriRepository
    {
        private readonly IDbHelper _db;

        public AsistanVeriRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<BugunOzeti> BugunOzetiGetirAsync(int kullaniciId)
        {
            // Koşullu SUM ile gelir/gider toplamı ve adetleri tek turda alınır.
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gelir' THEN 1 ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gider' THEN 1 ELSE 0 END), 0)
                FROM FinansalIslemler
                WHERE KullaniciId = @Uid AND CAST(IslemTarihi AS DATE) = CAST(GETDATE() AS DATE)";

            var sonuc = await _db.QueryFirstOrDefaultAsync(sql,
                r => new BugunOzeti(r.GetDecimal(0), r.GetDecimal(1), r.GetInt32(2), r.GetInt32(3)),
                new SqlParameter("@Uid", kullaniciId));

            return sonuc ?? new BugunOzeti(0, 0, 0, 0);
        }

        /// <inheritdoc />
        public async Task<AyVeTumZamanToplami> AyVeTumZamanToplaminiGetirAsync(int kullaniciId, DateTime ayBasi)
        {
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN IslemTarihi >= @AyBasi AND IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTarihi >= @AyBasi AND IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0)
                FROM FinansalIslemler
                WHERE KullaniciId = @Uid";

            var sonuc = await _db.QueryFirstOrDefaultAsync(sql,
                r => new AyVeTumZamanToplami(r.GetDecimal(0), r.GetDecimal(1), r.GetDecimal(2), r.GetDecimal(3)),
                new SqlParameter("@Uid", kullaniciId),
                new SqlParameter("@AyBasi", ayBasi));

            return sonuc ?? new AyVeTumZamanToplami(0, 0, 0, 0);
        }

        /// <inheritdoc />
        public async Task<BorcToplami> OdenmemisBorcToplaminiGetirAsync(int kullaniciId)
        {
            const string sql = @"
                SELECT COUNT(1), ISNULL(SUM(Tutar), 0)
                FROM OdemeHatirlaticilar
                WHERE KullaniciId = @Uid AND OdendiMi = 0";

            var sonuc = await _db.QueryFirstOrDefaultAsync(sql,
                r => new BorcToplami(r.GetInt32(0), r.GetDecimal(1)),
                new SqlParameter("@Uid", kullaniciId));

            return sonuc ?? new BorcToplami(0, 0);
        }

        /// <inheritdoc />
        public async Task<AyKarsilastirmaToplami> AyKarsilastirmaToplaminiGetirAsync(int kullaniciId, DateTime buAyBasi, DateTime gecenAyBasi)
        {
            // Geçen ayın aralığı yarı açıktır: [gecenAyBasi, buAyBasi). Bu ay ise buAyBasi'ndan itibaren her şeydir.
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN IslemTarihi >= @BuAyBas AND IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTarihi >= @BuAyBas AND IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTarihi >= @GecenAyBas AND IslemTarihi < @BuAyBas AND IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTarihi >= @GecenAyBas AND IslemTarihi < @BuAyBas AND IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0)
                FROM FinansalIslemler
                WHERE KullaniciId = @Uid AND IslemTarihi >= @GecenAyBas";

            var sonuc = await _db.QueryFirstOrDefaultAsync(sql,
                r => new AyKarsilastirmaToplami(r.GetDecimal(0), r.GetDecimal(1), r.GetDecimal(2), r.GetDecimal(3)),
                new SqlParameter("@Uid", kullaniciId),
                new SqlParameter("@BuAyBas", buAyBasi),
                new SqlParameter("@GecenAyBas", gecenAyBasi));

            return sonuc ?? new AyKarsilastirmaToplami(0, 0, 0, 0);
        }

        /// <inheritdoc />
        public async Task<decimal> TumZamanGiderToplaminiGetirAsync(int kullaniciId)
        {
            var sonuc = await _db.ExecuteScalarAsync(
                "SELECT ISNULL(SUM(Tutar), 0) FROM FinansalIslemler WHERE KullaniciId = @Uid AND IslemTuru = N'Gider'",
                new SqlParameter("@Uid", kullaniciId));

            return Convert.ToDecimal(sonuc ?? 0m);
        }

        /// <inheritdoc />
        public Task<List<KategoriTutari>> EnCokHarcananKategorileriGetirAsync(int kullaniciId)
        {
            const string sql = @"
                SELECT TOP 5 k.KategoriAdi, SUM(f.Tutar) AS Toplam, COUNT(1) AS Adet
                FROM FinansalIslemler f
                INNER JOIN Kategoriler k ON f.KategoriId = k.KategoriId
                WHERE f.KullaniciId = @Uid AND f.IslemTuru = N'Gider'
                GROUP BY k.KategoriAdi
                ORDER BY Toplam DESC";

            return _db.QueryAsync(sql,
                r => new KategoriTutari(r.GetString(0), r.GetDecimal(1), r.GetInt32(2)),
                new SqlParameter("@Uid", kullaniciId));
        }

        /// <inheritdoc />
        public Task<List<OdenmemisBorc>> OdenmemisBorclariGetirAsync(int kullaniciId)
        {
            const string sql = @"
                SELECT Baslik, Tutar, SonOdemeTarihi, KacGunOnceBildir
                FROM OdemeHatirlaticilar
                WHERE KullaniciId = @Uid AND OdendiMi = 0
                ORDER BY SonOdemeTarihi ASC";

            return _db.QueryAsync(sql,
                r => new OdenmemisBorc(r.GetString(0), r.GetDecimal(1), r.GetDateTime(2), r.GetInt32(3)),
                new SqlParameter("@Uid", kullaniciId));
        }

        /// <inheritdoc />
        public Task<List<CariHacmi>> EnYuksekHacimliCarileriGetirAsync(int kullaniciId)
        {
            // LEFT JOIN: hiç işlemi olmayan cari de listeye girebilsin. İşlem tarafında da KullaniciId eşleşmesi aranır.
            const string sql = @"
                SELECT TOP 5 c.CariAdi, c.CariTuru, COUNT(f.IslemId) AS Adet, ISNULL(SUM(f.Tutar), 0) AS Hacim
                FROM CariHesaplar c
                LEFT JOIN FinansalIslemler f ON c.CariId = f.CariId AND f.KullaniciId = c.KullaniciId
                WHERE c.KullaniciId = @Uid
                GROUP BY c.CariAdi, c.CariTuru
                ORDER BY Hacim DESC";

            return _db.QueryAsync(sql,
                r => new CariHacmi(r.GetString(0), r.GetString(1), r.GetInt32(2), r.GetDecimal(3)),
                new SqlParameter("@Uid", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<AyVeTumZamanTutari> GelirToplaminiGetirAsync(int kullaniciId, DateTime ayBasi)
        {
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN IslemTarihi >= @AyBasi THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(Tutar), 0)
                FROM FinansalIslemler
                WHERE KullaniciId = @Uid AND IslemTuru = N'Gelir'";

            var sonuc = await _db.QueryFirstOrDefaultAsync(sql,
                r => new AyVeTumZamanTutari(r.GetDecimal(0), r.GetDecimal(1)),
                new SqlParameter("@Uid", kullaniciId),
                new SqlParameter("@AyBasi", ayBasi));

            return sonuc ?? new AyVeTumZamanTutari(0, 0);
        }

        /// <inheritdoc />
        public Task<KategoriTutari?> EnBuyukGelirKategorisiniGetirAsync(int kullaniciId)
        {
            const string sql = @"
                SELECT TOP 1 k.KategoriAdi, SUM(f.Tutar) AS Toplam
                FROM FinansalIslemler f
                INNER JOIN Kategoriler k ON f.KategoriId = k.KategoriId
                WHERE f.KullaniciId = @Uid AND f.IslemTuru = N'Gelir'
                GROUP BY k.KategoriAdi
                ORDER BY Toplam DESC";

            return _db.QueryFirstOrDefaultAsync(sql,
                r => new KategoriTutari(r.GetString(0), r.GetDecimal(1)),
                new SqlParameter("@Uid", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<AyVeTumZamanTutari> GiderToplaminiGetirAsync(int kullaniciId, DateTime ayBasi)
        {
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN IslemTarihi >= @AyBasi THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(Tutar), 0)
                FROM FinansalIslemler
                WHERE KullaniciId = @Uid AND IslemTuru = N'Gider'";

            var sonuc = await _db.QueryFirstOrDefaultAsync(sql,
                r => new AyVeTumZamanTutari(r.GetDecimal(0), r.GetDecimal(1)),
                new SqlParameter("@Uid", kullaniciId),
                new SqlParameter("@AyBasi", ayBasi));

            return sonuc ?? new AyVeTumZamanTutari(0, 0);
        }

        /// <inheritdoc />
        public Task<KategoriTutari?> EnBuyukTekGideriGetirAsync(int kullaniciId)
        {
            const string sql = @"
                SELECT TOP 1 k.KategoriAdi, f.Tutar
                FROM FinansalIslemler f
                INNER JOIN Kategoriler k ON f.KategoriId = k.KategoriId
                WHERE f.KullaniciId = @Uid AND f.IslemTuru = N'Gider'
                ORDER BY f.Tutar DESC";

            return _db.QueryFirstOrDefaultAsync(sql,
                r => new KategoriTutari(r.GetString(0), r.GetDecimal(1)),
                new SqlParameter("@Uid", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<AylikGelirGider> AylikGelirGiderGetirAsync(int kullaniciId, DateTime ayBasi)
        {
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0)
                FROM FinansalIslemler
                WHERE KullaniciId = @Uid AND IslemTarihi >= @AyBasi";

            var sonuc = await _db.QueryFirstOrDefaultAsync(sql,
                r => new AylikGelirGider(r.GetDecimal(0), r.GetDecimal(1)),
                new SqlParameter("@Uid", kullaniciId),
                new SqlParameter("@AyBasi", ayBasi));

            return sonuc ?? new AylikGelirGider(0, 0);
        }

        /// <inheritdoc />
        public async Task<BorcToplami> GecikenBorcToplaminiGetirAsync(int kullaniciId)
        {
            const string sql = @"
                SELECT COUNT(1), ISNULL(SUM(Tutar), 0)
                FROM OdemeHatirlaticilar
                WHERE KullaniciId = @Uid AND OdendiMi = 0 AND SonOdemeTarihi < CAST(GETDATE() AS DATE)";

            var sonuc = await _db.QueryFirstOrDefaultAsync(sql,
                r => new BorcToplami(r.GetInt32(0), r.GetDecimal(1)),
                new SqlParameter("@Uid", kullaniciId));

            return sonuc ?? new BorcToplami(0, 0);
        }

        /// <inheritdoc />
        public Task<KategoriTutari?> AyinBaskinGiderKategorisiniGetirAsync(int kullaniciId, DateTime ayBasi)
        {
            const string sql = @"
                SELECT TOP 1 k.KategoriAdi, SUM(f.Tutar)
                FROM FinansalIslemler f
                INNER JOIN Kategoriler k ON f.KategoriId = k.KategoriId
                WHERE f.KullaniciId = @Uid AND f.IslemTuru = N'Gider' AND f.IslemTarihi >= @AyBasi
                GROUP BY k.KategoriAdi
                ORDER BY SUM(f.Tutar) DESC";

            return _db.QueryFirstOrDefaultAsync(sql,
                r => new KategoriTutari(r.GetString(0), r.GetDecimal(1)),
                new SqlParameter("@Uid", kullaniciId),
                new SqlParameter("@AyBasi", ayBasi));
        }
    }
}
