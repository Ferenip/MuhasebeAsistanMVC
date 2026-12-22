using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IKullaniciRepository"/>'nin ADO.NET uygulaması.
    /// Tüm veritabanı sorgularını parametreli olarak <see cref="IDbHelper"/> üzerinden çalıştırır;
    /// iş kuralı veya mesaj içermez.
    /// </summary>
    public class KullaniciRepository : IKullaniciRepository
    {
        private readonly IDbHelper _db;

        public KullaniciRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<bool> AktifMiAsync(int kullaniciId)
        {
            // Admin kullanıcıyı pasife aldığında veya sildiğinde oturumun anında düşmesi için kullanılır
            const string sql = "SELECT COUNT(1) FROM Kullanicilar WHERE KullaniciId = @Id AND AktifMi = 1";
            var sonuc = await _db.ExecuteScalarAsync(sql, new SqlParameter("@Id", kullaniciId));
            return sonuc != null && sonuc != DBNull.Value && Convert.ToInt32(sonuc) > 0;
        }

        /// <inheritdoc />
        public Task<KullaniciGirisKaydi?> GirisIcinBulAsync(string kullaniciAdiVeyaEposta)
        {
            // Giriş ekranında kullanıcı adı veya e-posta tek alandan alınır; rol adı claim oluşturmak için birleştirilir
            const string sql = @"
                SELECT k.KullaniciId, k.AdSoyad, k.IsletmeAdi, k.KullaniciAdi, k.Eposta, k.SifreHash, k.AktifMi, r.RolAdi
                FROM Kullanicilar k
                INNER JOIN Roller r ON k.RolId = r.RolId
                WHERE k.KullaniciAdi = @Giris OR k.Eposta = @Giris";

            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => new KullaniciGirisKaydi(
                    KullaniciId: r.GetInt32(0),
                    AdSoyad: r.GetString(1),
                    IsletmeAdi: r.GetString(2),
                    KullaniciAdi: r.GetString(3),
                    Eposta: r.GetString(4),
                    SifreHash: r.GetString(5),
                    AktifMi: r.GetBoolean(6),
                    RolAdi: r.GetString(7)),
                new SqlParameter("@Giris", kullaniciAdiVeyaEposta));
        }

        /// <inheritdoc />
        public async Task<bool> KullaniciAdiVarMiAsync(string kullaniciAdi)
        {
            const string sql = "SELECT COUNT(1) FROM Kullanicilar WHERE KullaniciAdi = @KullaniciAdi";
            var sonuc = await _db.ExecuteScalarAsync(sql, new SqlParameter("@KullaniciAdi", kullaniciAdi));
            return sonuc != null && sonuc != DBNull.Value && Convert.ToInt32(sonuc) > 0;
        }

        /// <inheritdoc />
        public async Task<bool> EpostaVarMiAsync(string eposta, int? haricKullaniciId = null)
        {
            if (haricKullaniciId.HasValue)
            {
                const string guncelleSql = "SELECT COUNT(1) FROM Kullanicilar WHERE Eposta = @Eposta AND KullaniciId <> @KullaniciId";
                var cakisma = await _db.ExecuteScalarAsync(
                    guncelleSql,
                    new SqlParameter("@Eposta", eposta),
                    new SqlParameter("@KullaniciId", haricKullaniciId.Value));
                return cakisma != null && cakisma != DBNull.Value && Convert.ToInt32(cakisma) > 0;
            }

            const string kayitSql = "SELECT COUNT(1) FROM Kullanicilar WHERE Eposta = @Eposta";
            var sonuc = await _db.ExecuteScalarAsync(kayitSql, new SqlParameter("@Eposta", eposta));
            return sonuc != null && sonuc != DBNull.Value && Convert.ToInt32(sonuc) > 0;
        }

        /// <inheritdoc />
        public async Task<int?> RolIdGetirAsync(string rolAdi)
        {
            const string sql = "SELECT RolId FROM Roller WHERE RolAdi = @RolAdi";
            var sonuc = await _db.ExecuteScalarAsync(sql, new SqlParameter("@RolAdi", rolAdi));
            return sonuc == null || sonuc == DBNull.Value ? null : Convert.ToInt32(sonuc);
        }

        /// <inheritdoc />
        public Task EkleAsync(YeniKullaniciKaydi kayit)
        {
            const string sql = @"
                INSERT INTO Kullanicilar (RolId, AdSoyad, IsletmeAdi, KullaniciAdi, Eposta, Telefon, SifreHash, AktifMi)
                VALUES (@RolId, @AdSoyad, @IsletmeAdi, @KullaniciAdi, @Eposta, @Telefon, @SifreHash, 1)";

            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@RolId", kayit.RolId),
                new SqlParameter("@AdSoyad", kayit.AdSoyad),
                new SqlParameter("@IsletmeAdi", kayit.IsletmeAdi),
                new SqlParameter("@KullaniciAdi", kayit.KullaniciAdi),
                new SqlParameter("@Eposta", kayit.Eposta),
                new SqlParameter("@Telefon", kayit.Telefon),
                new SqlParameter("@SifreHash", kayit.SifreHash));
        }

        /// <inheritdoc />
        public Task<KullaniciKurtarmaKaydi?> KurtarmaIcinBulAsync(string kullaniciAdi, string eposta)
        {
            const string sql = @"
                SELECT KullaniciId, AdSoyad, Eposta, AktifMi
                FROM Kullanicilar
                WHERE KullaniciAdi = @KullaniciAdi AND Eposta = @Eposta";

            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => new KullaniciKurtarmaKaydi(
                    KullaniciId: r.GetInt32(0),
                    AdSoyad: r.GetString(1),
                    Eposta: r.GetString(2),
                    AktifMi: r.GetBoolean(3)),
                new SqlParameter("@KullaniciAdi", kullaniciAdi),
                new SqlParameter("@Eposta", eposta));
        }

        /// <inheritdoc />
        public async Task<string?> KullaniciAdiGetirAsync(int kullaniciId)
        {
            const string sql = "SELECT KullaniciAdi FROM Kullanicilar WHERE KullaniciId = @KullaniciId";
            var sonuc = await _db.ExecuteScalarAsync(sql, new SqlParameter("@KullaniciId", kullaniciId));
            return sonuc == null || sonuc == DBNull.Value ? null : sonuc.ToString();
        }

        /// <inheritdoc />
        public async Task<string?> SifreHashGetirAsync(int kullaniciId)
        {
            const string sql = "SELECT SifreHash FROM Kullanicilar WHERE KullaniciId = @KullaniciId";
            var sonuc = await _db.ExecuteScalarAsync(sql, new SqlParameter("@KullaniciId", kullaniciId));
            return sonuc == null || sonuc == DBNull.Value ? null : sonuc.ToString();
        }

        /// <inheritdoc />
        public Task SifreHashGuncelleAsync(int kullaniciId, string yeniHash)
        {
            const string sql = "UPDATE Kullanicilar SET SifreHash = @SifreHash WHERE KullaniciId = @KullaniciId";
            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@SifreHash", yeniHash),
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public Task<KullaniciIletisimKaydi?> AktifIletisimBilgisiGetirAsync(int kullaniciId)
        {
            const string sql = "SELECT AdSoyad, Eposta FROM Kullanicilar WHERE KullaniciId = @KullaniciId AND AktifMi = 1";
            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => new KullaniciIletisimKaydi(
                    AdSoyad: r.GetString(0),
                    Eposta: r.GetString(1)),
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<string?> EpostaGetirAsync(int kullaniciId)
        {
            const string sql = "SELECT Eposta FROM Kullanicilar WHERE KullaniciId = @KullaniciId";
            var sonuc = await _db.ExecuteScalarAsync(sql, new SqlParameter("@KullaniciId", kullaniciId));
            return sonuc == null || sonuc == DBNull.Value ? null : sonuc.ToString();
        }

        /// <inheritdoc />
        public Task ProfilBilgileriniGuncelleAsync(int kullaniciId, string adSoyad, string isletmeAdi, string eposta, string telefon)
        {
            const string sql = @"
                UPDATE Kullanicilar
                SET AdSoyad = @AdSoyad, IsletmeAdi = @IsletmeAdi, Eposta = @Eposta, Telefon = @Telefon
                WHERE KullaniciId = @KullaniciId";

            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@AdSoyad", adSoyad),
                new SqlParameter("@IsletmeAdi", isletmeAdi),
                new SqlParameter("@Eposta", eposta),
                new SqlParameter("@Telefon", telefon),
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<bool> HesabiVeVerileriniSilAsync(int kullaniciId)
        {
            // Yabancı anahtar (FK) kısıtları yüzünden önce tüm alt tablolar bağımlılık sırasıyla silinir,
            // en son Kullanicilar satırı kaldırılır. Tek transaction sayesinde yarıda kalma riski yoktur.
            var silmeAdimlari = new[]
            {
                @"DELETE FROM AsistanGecmisi
                  WHERE KullaniciId = @KullaniciId
                     OR SohbetId IN (SELECT SohbetId FROM AsistanSohbetler WHERE KullaniciId = @KullaniciId)",
                "DELETE FROM AsistanSohbetler    WHERE KullaniciId = @KullaniciId",
                "DELETE FROM DogrulamaKodlari    WHERE KullaniciId = @KullaniciId",
                "DELETE FROM OdemeHatirlaticilar WHERE KullaniciId = @KullaniciId",
                "DELETE FROM FinansalIslemler    WHERE KullaniciId = @KullaniciId",
                "DELETE FROM CariHesaplar        WHERE KullaniciId = @KullaniciId"
            };

            using var conn = _db.GetConnection();
            await conn.OpenAsync();
            using var tx = conn.BeginTransaction();

            try
            {
                foreach (string sql in silmeAdimlari)
                {
                    using var cmd = new SqlCommand(sql, conn, tx);
                    cmd.Parameters.Add(new SqlParameter("@KullaniciId", kullaniciId));
                    await cmd.ExecuteNonQueryAsync();
                }

                int silinenKullanici;
                using (var cmd = new SqlCommand("DELETE FROM Kullanicilar WHERE KullaniciId = @KullaniciId", conn, tx))
                {
                    cmd.Parameters.Add(new SqlParameter("@KullaniciId", kullaniciId));
                    silinenKullanici = await cmd.ExecuteNonQueryAsync();
                }

                tx.Commit();
                return silinenKullanici > 0;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }
}
