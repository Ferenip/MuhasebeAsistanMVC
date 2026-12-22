using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IDogrulamaKoduRepository"/>'nin ADO.NET uygulaması.
    /// Yalnızca <c>DogrulamaKodlari</c> tablosu üzerindeki sorguları çalıştırır.
    /// </summary>
    public class DogrulamaKoduRepository : IDogrulamaKoduRepository
    {
        private readonly IDbHelper _db;

        public DogrulamaKoduRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<DateTime?> SonOlusturmaTarihiGetirAsync(int kullaniciId, string amac)
        {
            const string sql = @"
                SELECT TOP 1 OlusturmaTarihi
                FROM DogrulamaKodlari
                WHERE KullaniciId = @KullaniciId AND Amac = @Amac
                ORDER BY OlusturmaTarihi DESC";

            var sonuc = await _db.ExecuteScalarAsync(
                sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@Amac", amac));

            return sonuc == null || sonuc == DBNull.Value ? null : (DateTime)sonuc;
        }

        /// <inheritdoc />
        public Task OncekiKodlariIptalEtAsync(int kullaniciId, string amac)
        {
            const string sql = @"
                UPDATE DogrulamaKodlari
                SET KullanildiMi = 1
                WHERE KullaniciId = @KullaniciId AND Amac = @Amac AND KullanildiMi = 0";

            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@Amac", amac));
        }

        /// <inheritdoc />
        public Task EkleAsync(int kullaniciId, string kodHash, string amac, DateTime bitisTarihi)
        {
            const string sql = @"
                INSERT INTO DogrulamaKodlari (KullaniciId, Kod, Amac, BitisTarihi, KullanildiMi, HataliDenemeSayisi)
                VALUES (@KullaniciId, @Kod, @Amac, @BitisTarihi, 0, 0)";

            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@Kod", kodHash),
                new SqlParameter("@Amac", amac),
                new SqlParameter("@BitisTarihi", bitisTarihi));
        }

        /// <inheritdoc />
        public Task SilAsync(int kullaniciId, string amac, string kodHash)
        {
            const string sql = @"
                DELETE FROM DogrulamaKodlari
                WHERE KullaniciId = @KullaniciId AND Amac = @Amac AND Kod = @Kod";

            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@Amac", amac),
                new SqlParameter("@Kod", kodHash));
        }

        /// <inheritdoc />
        public Task<AktifDogrulamaKoduKaydi?> SonAktifKoduBulAsync(int kullaniciId, string amac)
        {
            const string sql = @"
                SELECT TOP 1 KodId, Kod, BitisTarihi, HataliDenemeSayisi
                FROM DogrulamaKodlari
                WHERE KullaniciId = @KullaniciId AND Amac = @Amac AND KullanildiMi = 0
                ORDER BY OlusturmaTarihi DESC";

            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => new AktifDogrulamaKoduKaydi(
                    KodId: r.GetInt32(0),
                    KodHash: r.GetString(1),
                    BitisTarihi: r.GetDateTime(2),
                    HataliDenemeSayisi: r.GetInt32(3)),
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@Amac", amac));
        }

        /// <inheritdoc />
        public Task HataliDenemeArtirAsync(int kodId)
        {
            const string sql = "UPDATE DogrulamaKodlari SET HataliDenemeSayisi = HataliDenemeSayisi + 1 WHERE KodId = @KodId";
            return _db.ExecuteNonQueryAsync(sql, new SqlParameter("@KodId", kodId));
        }

        /// <inheritdoc />
        public Task KoduTuketAsync(int kodId)
        {
            const string sql = "UPDATE DogrulamaKodlari SET KullanildiMi = 1 WHERE KodId = @KodId";
            return _db.ExecuteNonQueryAsync(sql, new SqlParameter("@KodId", kodId));
        }
    }
}
