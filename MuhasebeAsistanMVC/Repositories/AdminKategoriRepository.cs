using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IAdminKategoriRepository"/> uygulaması: ortak kategorilerin (<c>Kategoriler</c> tablosu)
    /// listeleme, ekleme, güncelleme, durum değiştirme, silme ve çakışma/kullanım sorgularını yürütür.
    /// İş kuralları (tür doğrulama, çakışma kararı, kullanımda kategori silme engeli) servis katmanındadır.
    /// </summary>
    public class AdminKategoriRepository : IAdminKategoriRepository
    {
        private readonly IDbHelper _db;

        public AdminKategoriRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<(List<AdminKategoriSatirViewModel> Satirlar, int ToplamKayit)> ListeGetirAsync(
            string? arama, string? tur, string? durum, int sayfa, int sayfaBoyutu)
        {
            // 1) Dinamik WHERE: ortak kategorilerde sahiplik filtresi olmadığı için başlangıç koşulu sabit doğrudur.
            var filtre = new SorguFiltresi("1 = @Sabit", "@Sabit", 1);

            if (!string.IsNullOrWhiteSpace(arama))
                filtre.Ekle("k.KategoriAdi LIKE @Arama", "@Arama", $"%{arama.Trim()}%");

            if (tur == "Gelir" || tur == "Gider")
                filtre.Ekle("k.Tur = @Tur", "@Tur", tur);

            if (durum == "Aktif")
                filtre.Ekle("k.AktifMi = 1");
            else if (durum == "Pasif")
                filtre.Ekle("k.AktifMi = 0");

            // 2) Sayfalama için filtreye uyan toplam kategori adedi.
            string countSql = $"SELECT COUNT(1) FROM Kategoriler k {filtre.WhereSql}";
            int toplamKayit = Convert.ToInt32(
                await _db.ExecuteScalarAsync(countSql, filtre.Parametreler()) ?? 0);

            // 3) Sayfalanmış kategori listesi: her kategorinin mali hareketlerde kaç kez kullanıldığı da hesaplanır.
            string listSql = $@"
                SELECT k.KategoriId, k.KategoriAdi, k.Tur, k.AktifMi, COUNT(f.IslemId) AS KullanimSayisi
                FROM Kategoriler k
                LEFT JOIN FinansalIslemler f ON k.KategoriId = f.KategoriId
                {filtre.WhereSql}
                GROUP BY k.KategoriId, k.KategoriAdi, k.Tur, k.AktifMi
                ORDER BY k.Tur ASC, k.KategoriAdi ASC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            // Aynı filtre iki ayrı komutta kullanıldığı için parametreler yeniden üretilir.
            var listeParametreleri = filtre.Parametreler().ToList();
            listeParametreleri.Add(new SqlParameter("@Offset", (sayfa - 1) * sayfaBoyutu));
            listeParametreleri.Add(new SqlParameter("@PageSize", sayfaBoyutu));

            var satirlar = await _db.QueryAsync(
                listSql,
                r => new AdminKategoriSatirViewModel
                {
                    KategoriId = r.GetInt32(0),
                    KategoriAdi = r.GetString(1),
                    Tur = r.GetString(2),
                    AktifMi = r.GetBoolean(3),
                    KullanimSayisi = r.GetInt32(4)
                },
                listeParametreleri.ToArray());

            return (satirlar, toplamKayit);
        }

        /// <inheritdoc />
        public Task<AdminKategoriFormViewModel?> GetirAsync(int kategoriId)
        {
            const string sql = @"
                SELECT KategoriId, KategoriAdi, Tur, AktifMi
                FROM Kategoriler
                WHERE KategoriId = @Id";

            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => new AdminKategoriFormViewModel
                {
                    KategoriId = r.GetInt32(0),
                    KategoriAdi = r.GetString(1),
                    Tur = r.GetString(2),
                    AktifMi = r.GetBoolean(3)
                },
                new SqlParameter("@Id", kategoriId));
        }

        /// <inheritdoc />
        public Task EkleAsync(string kategoriAdi, string tur, bool aktifMi)
        {
            const string sql = @"
                INSERT INTO Kategoriler (KategoriAdi, Tur, AktifMi)
                VALUES (@Ad, @Tur, @AktifMi)";

            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@Ad", kategoriAdi),
                new SqlParameter("@Tur", tur),
                new SqlParameter("@AktifMi", aktifMi));
        }

        /// <inheritdoc />
        public Task<int> GuncelleAsync(int kategoriId, string kategoriAdi, string tur, bool aktifMi)
        {
            const string sql = @"
                UPDATE Kategoriler
                SET KategoriAdi = @Ad, Tur = @Tur, AktifMi = @AktifMi
                WHERE KategoriId = @Id";

            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@Ad", kategoriAdi),
                new SqlParameter("@Tur", tur),
                new SqlParameter("@AktifMi", aktifMi),
                new SqlParameter("@Id", kategoriId));
        }

        /// <inheritdoc />
        public Task<int> DurumDegistirAsync(int kategoriId)
        {
            const string sql = @"
                UPDATE Kategoriler
                SET AktifMi = CASE WHEN AktifMi = 1 THEN 0 ELSE 1 END
                WHERE KategoriId = @Id";

            return _db.ExecuteNonQueryAsync(sql, new SqlParameter("@Id", kategoriId));
        }

        /// <inheritdoc />
        public Task<int> SilAsync(int kategoriId)
        {
            return _db.ExecuteNonQueryAsync(
                "DELETE FROM Kategoriler WHERE KategoriId = @Id",
                new SqlParameter("@Id", kategoriId));
        }

        /// <inheritdoc />
        public async Task<bool> AdCakismasiVarMiAsync(string kategoriAdi, string tur, int? haricKategoriId)
        {
            var filtre = new SorguFiltresi("KategoriAdi = @Ad", "@Ad", kategoriAdi)
                .Ekle("Tur = @Tur", "@Tur", tur);

            // Düzenleme sırasında kategorinin kendisi çakışma sayılmasın diye dışarıda bırakılır.
            if (haricKategoriId.HasValue)
                filtre.Ekle("KategoriId <> @Id", "@Id", haricKategoriId.Value);

            var adet = await _db.ExecuteScalarAsync(
                $"SELECT COUNT(1) FROM Kategoriler {filtre.WhereSql}",
                filtre.Parametreler());

            return Convert.ToInt32(adet ?? 0) > 0;
        }

        /// <inheritdoc />
        public async Task<int> KullanimSayisiGetirAsync(int kategoriId)
        {
            var adet = await _db.ExecuteScalarAsync(
                "SELECT COUNT(1) FROM FinansalIslemler WHERE KategoriId = @Id",
                new SqlParameter("@Id", kategoriId));

            return Convert.ToInt32(adet ?? 0);
        }
    }
}
