using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IAsistanRepository"/> uygulaması: sohbet geçmişi için ADO.NET sorguları.
    /// Veritabanına <see cref="IDbHelper"/> üzerinden erişir.
    /// </summary>
    public class AsistanRepository : IAsistanRepository
    {
        private readonly IDbHelper _db;

        public AsistanRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public Task<List<AsistanSohbetOzetViewModel>> SohbetleriGetirAsync(int kullaniciId)
        {
            // LEFT JOIN: hiç mesajı olmayan sohbet de listede görünsün (MesajSayisi = 0).
            const string sql = @"
                SELECT s.SohbetId, s.Baslik, s.SonMesajTarihi, COUNT(g.GecmisId) AS MesajSayisi
                FROM AsistanSohbetler s
                LEFT JOIN AsistanGecmisi g ON s.SohbetId = g.SohbetId
                WHERE s.KullaniciId = @KullaniciId
                GROUP BY s.SohbetId, s.Baslik, s.SonMesajTarihi
                ORDER BY s.SonMesajTarihi DESC, s.SohbetId DESC";

            return _db.QueryAsync(sql,
                r => new AsistanSohbetOzetViewModel
                {
                    SohbetId = r.GetInt32(0),
                    Baslik = r.GetString(1),
                    SonMesajTarihi = r.GetDateTime(2),
                    MesajSayisi = r.GetInt32(3)
                },
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<string?> SohbetBasliginiGetirAsync(int kullaniciId, int sohbetId)
        {
            // KullaniciId filtresi IDOR korumasıdır: başkasının sohbet numarası verilirse sonuç null olur.
            var sonuc = await _db.ExecuteScalarAsync(
                "SELECT Baslik FROM AsistanSohbetler WHERE SohbetId = @SohbetId AND KullaniciId = @KullaniciId",
                new SqlParameter("@SohbetId", sohbetId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return sonuc?.ToString();
        }

        /// <inheritdoc />
        public Task<List<AsistanMesajViewModel>> MesajlariGetirAsync(int kullaniciId, int sohbetId)
        {
            // Sohbet tablosuyla JOIN yapılmasının nedeni sahiplik kontrolü: mesajlar yalnızca sohbetin sahibine gösterilir.
            const string sql = @"
                SELECT g.GecmisId, g.Soru, g.Cevap, g.Tarih
                FROM AsistanGecmisi g
                INNER JOIN AsistanSohbetler s ON g.SohbetId = s.SohbetId
                WHERE g.SohbetId = @SohbetId AND s.KullaniciId = @KullaniciId
                ORDER BY g.Tarih ASC, g.GecmisId ASC";

            return _db.QueryAsync(sql,
                r => new AsistanMesajViewModel
                {
                    GecmisId = r.GetInt32(0),
                    Soru = r.GetString(1),
                    Cevap = r.GetString(2),
                    Tarih = r.GetDateTime(3)
                },
                new SqlParameter("@SohbetId", sohbetId),
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<int> YeniSohbetEkleAsync(int kullaniciId, string baslik)
        {
            const string sql = @"
                INSERT INTO AsistanSohbetler (KullaniciId, Baslik, OlusturmaTarihi, SonMesajTarihi)
                OUTPUT INSERTED.SohbetId
                VALUES (@KullaniciId, @Baslik, GETDATE(), GETDATE())";

            var yeniId = await _db.ExecuteScalarAsync(sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@Baslik", baslik));

            return Convert.ToInt32(yeniId);
        }

        /// <inheritdoc />
        public async Task SohbetTarihiniGuncelleAsync(int kullaniciId, int sohbetId)
        {
            await _db.ExecuteNonQueryAsync(
                "UPDATE AsistanSohbetler SET SonMesajTarihi = GETDATE() WHERE SohbetId = @SohbetId AND KullaniciId = @KullaniciId",
                new SqlParameter("@SohbetId", sohbetId),
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task MesajEkleAsync(int kullaniciId, int sohbetId, string soru, string cevap)
        {
            const string sql = @"
                INSERT INTO AsistanGecmisi (KullaniciId, SohbetId, Soru, Cevap, Tarih)
                VALUES (@KullaniciId, @SohbetId, @Soru, @Cevap, GETDATE())";

            await _db.ExecuteNonQueryAsync(sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@SohbetId", sohbetId),
                new SqlParameter("@Soru", soru),
                new SqlParameter("@Cevap", cevap));
        }

        /// <inheritdoc />
        public async Task<bool> MesajSilAsync(int gecmisId, int kullaniciId)
        {
            int silinen = await _db.ExecuteNonQueryAsync(
                "DELETE FROM AsistanGecmisi WHERE GecmisId = @GecmisId AND KullaniciId = @KullaniciId",
                new SqlParameter("@GecmisId", gecmisId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return silinen > 0;
        }

        /// <inheritdoc />
        public async Task<bool> SohbetSilAsync(int sohbetId, int kullaniciId)
        {
            // 1) Önce sohbetin mesajları, 2) sonra sohbetin kendisi silinir.
            await _db.ExecuteNonQueryAsync(
                "DELETE FROM AsistanGecmisi WHERE SohbetId = @SohbetId AND KullaniciId = @KullaniciId",
                new SqlParameter("@SohbetId", sohbetId),
                new SqlParameter("@KullaniciId", kullaniciId));

            int silinen = await _db.ExecuteNonQueryAsync(
                "DELETE FROM AsistanSohbetler WHERE SohbetId = @SohbetId AND KullaniciId = @KullaniciId",
                new SqlParameter("@SohbetId", sohbetId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return silinen > 0;
        }

        /// <inheritdoc />
        public async Task GecmisiTemizleAsync(int kullaniciId)
        {
            await _db.ExecuteNonQueryAsync(
                "DELETE FROM AsistanGecmisi WHERE KullaniciId = @KullaniciId",
                new SqlParameter("@KullaniciId", kullaniciId));

            await _db.ExecuteNonQueryAsync(
                "DELETE FROM AsistanSohbetler WHERE KullaniciId = @KullaniciId",
                new SqlParameter("@KullaniciId", kullaniciId));
        }
    }
}
