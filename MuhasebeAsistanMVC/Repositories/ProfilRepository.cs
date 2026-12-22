using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IProfilRepository"/>'nin ADO.NET uygulaması.
    /// Profil sayfasındaki kullanıcı bilgileri ve finansal özet/seri verilerini okur.
    /// </summary>
    public class ProfilRepository : IProfilRepository
    {
        private readonly IDbHelper _db;

        public ProfilRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public Task<ProfilBilgiViewModel?> ProfilBilgisiGetirAsync(int kullaniciId)
        {
            const string sql = @"
                SELECT KullaniciAdi, AdSoyad, IsletmeAdi, Eposta, Telefon, OlusturmaTarihi
                FROM Kullanicilar
                WHERE KullaniciId = @KullaniciId";

            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => new ProfilBilgiViewModel
                {
                    KullaniciAdi = r.GetString(0),
                    AdSoyad = r.GetString(1),
                    IsletmeAdi = r.GetString(2),
                    Eposta = r.GetString(3),
                    Telefon = r.GetString(4),
                    OlusturmaTarihi = r.GetDateTime(5)
                },
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<GenelFinansOzeti> GenelFinansOzetiGetirAsync(int kullaniciId)
        {
            // Kullanıcının tüm zamanlardaki gelir, gider ve toplam işlem adedini tek taramada özetler
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gelir' THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN IslemTuru = N'Gider' THEN Tutar ELSE 0 END), 0),
                    COUNT(1)
                FROM FinansalIslemler
                WHERE KullaniciId = @KullaniciId";

            var ozet = await _db.QueryFirstOrDefaultAsync(
                sql,
                r => new GenelFinansOzeti(
                    ToplamGelir: r.GetDecimal(0),
                    ToplamGider: r.GetDecimal(1),
                    ToplamIslemSayisi: r.GetInt32(2)),
                new SqlParameter("@KullaniciId", kullaniciId));

            return ozet ?? new GenelFinansOzeti(0, 0, 0);
        }

        /// <inheritdoc />
        public Task<List<FinansalHareketOzetSatiri>> DonemHareketleriniGetirAsync(int kullaniciId, DateTime baslangicTarihi)
        {
            // Son 6 ay / son 6 hafta penceresindeki hareketleri tek sorguda getirir; dönemsel toplama servis katmanındadır
            const string sql = @"
                SELECT IslemTarihi, IslemTuru, Tutar
                FROM FinansalIslemler
                WHERE KullaniciId = @KullaniciId AND IslemTarihi >= @Baslangic";

            return _db.QueryAsync(
                sql,
                r => new FinansalHareketOzetSatiri(
                    Tarih: r.GetDateTime(0).Date,
                    IslemTuru: r.GetString(1),
                    Tutar: r.GetDecimal(2)),
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@Baslangic", baslangicTarihi));
        }
    }
}
