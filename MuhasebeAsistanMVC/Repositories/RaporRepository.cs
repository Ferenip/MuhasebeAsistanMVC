using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IRaporRepository"/> uygulaması. Excel raporu üretimi için yalnızca okuma sorguları içerir.
    /// </summary>
    public class RaporRepository : IRaporRepository
    {
        private readonly IDbHelper _db;

        public RaporRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public Task<List<RaporIslemSatiri>> IslemleriGetirAsync(int kullaniciId)
        {
            // Kullanıcının tüm mali hareketlerini kategori ve cari adıyla birlikte (boş olanlar '-' veya '') getirir.
            const string sql = @"
                SELECT f.IslemTarihi, f.IslemTuru, k.KategoriAdi, ISNULL(c.CariAdi, N'-'),
                       f.Tutar, ISNULL(f.FaturaNo, N'-'), ISNULL(f.Aciklama, N'')
                FROM FinansalIslemler f
                INNER JOIN Kategoriler k ON f.KategoriId = k.KategoriId
                LEFT JOIN CariHesaplar c ON f.CariId = c.CariId
                WHERE f.KullaniciId = @KullaniciId
                ORDER BY f.IslemTarihi DESC, f.IslemId DESC";

            return _db.QueryAsync(
                sql,
                r => new RaporIslemSatiri(
                    Tarih: r.GetDateTime(0),
                    Tur: r.GetString(1),
                    Kategori: r.GetString(2),
                    Cari: r.GetString(3),
                    Tutar: r.GetDecimal(4),
                    FaturaNo: r.GetString(5),
                    Aciklama: r.GetString(6)),
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public Task<List<RaporBorcSatiri>> BorclariGetirAsync(int kullaniciId)
        {
            // Kullanıcının tüm ödeme hatırlatıcılarını önce ödenmemişler üstte olacak şekilde vade sırasıyla getirir.
            const string sql = @"
                SELECT h.Baslik, ISNULL(c.CariAdi, N'-'), h.Tutar, h.SonOdemeTarihi, h.OdendiMi, ISNULL(h.Aciklama, N'')
                FROM OdemeHatirlaticilar h
                LEFT JOIN CariHesaplar c ON h.CariId = c.CariId
                WHERE h.KullaniciId = @KullaniciId
                ORDER BY h.OdendiMi ASC, h.SonOdemeTarihi ASC";

            return _db.QueryAsync(
                sql,
                r => new RaporBorcSatiri(
                    Baslik: r.GetString(0),
                    Cari: r.GetString(1),
                    Tutar: r.GetDecimal(2),
                    Vade: r.GetDateTime(3),
                    OdendiMi: r.GetBoolean(4),
                    Aciklama: r.GetString(5)),
                new SqlParameter("@KullaniciId", kullaniciId));
        }
    }
}
