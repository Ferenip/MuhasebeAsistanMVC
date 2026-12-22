using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IAdminKullaniciRepository"/> uygulaması: yönetim panelindeki kullanıcı listeleme ve
    /// hesap aktif/pasif yapma sorgularını yürütür. İş kuralları (kendi hesabını pasife alamama gibi)
    /// <see cref="Services.AdminService"/> katmanına aittir.
    /// </summary>
    public class AdminKullaniciRepository : IAdminKullaniciRepository
    {
        private readonly IDbHelper _db;

        public AdminKullaniciRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<(List<AdminKullaniciSatirViewModel> Satirlar, int ToplamKayit)> ListeGetirAsync(
            string? arama, string? durum, string? rol, string sirala, int sayfa, int sayfaBoyutu)
        {
            // 1) Dinamik WHERE: admin tüm hesapları görebildiği için sahiplik filtresi yoktur;
            //    SorguFiltresi başlangıç koşulu sabit doğru olarak verilir, tüm kullanıcı girdileri parametredir.
            var filtre = new SorguFiltresi("1 = @Sabit", "@Sabit", 1);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                filtre.Ekle(
                    "(k.AdSoyad LIKE @Arama OR k.IsletmeAdi LIKE @Arama OR k.KullaniciAdi LIKE @Arama OR k.Eposta LIKE @Arama)",
                    "@Arama", $"%{arama.Trim()}%");
            }

            if (durum == "Aktif")
                filtre.Ekle("k.AktifMi = 1");
            else if (durum == "Pasif")
                filtre.Ekle("k.AktifMi = 0");

            if (rol == "Admin" || rol == "Kullanici")
                filtre.Ekle("r.RolAdi = @Rol", "@Rol", rol);

            // 2) SQL Injection koruması: sıralama ifadesi yalnızca sabit beyaz listeden seçilir.
            string orderBy = sirala switch
            {
                "eski" => "ORDER BY k.OlusturmaTarihi ASC, k.KullaniciId ASC",
                "ad_asc" => "ORDER BY k.AdSoyad ASC",
                "isletme_asc" => "ORDER BY k.IsletmeAdi ASC",
                _ => "ORDER BY k.OlusturmaTarihi DESC, k.KullaniciId DESC"
            };

            // 3) Sayfalama için filtreye uyan toplam kullanıcı sayısı.
            string countSql = $@"
                SELECT COUNT(1)
                FROM Kullanicilar k
                INNER JOIN Roller r ON k.RolId = r.RolId
                {filtre.WhereSql}";

            int toplamKayit = Convert.ToInt32(
                await _db.ExecuteScalarAsync(countSql, filtre.Parametreler()) ?? 0);

            // 4) İstenen sayfanın kullanıcı satırları.
            string listSql = $@"
                SELECT k.KullaniciId, k.AdSoyad, k.IsletmeAdi, k.KullaniciAdi,
                       k.Eposta, k.Telefon, r.RolAdi, k.AktifMi, k.OlusturmaTarihi
                FROM Kullanicilar k
                INNER JOIN Roller r ON k.RolId = r.RolId
                {filtre.WhereSql}
                {orderBy}
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            // SqlParameter nesneleri tek bir komutta kullanılabildiği için filtre parametreleri yeniden üretilir.
            var listeParametreleri = filtre.Parametreler().ToList();
            listeParametreleri.Add(new SqlParameter("@Offset", (sayfa - 1) * sayfaBoyutu));
            listeParametreleri.Add(new SqlParameter("@PageSize", sayfaBoyutu));

            var satirlar = await _db.QueryAsync(
                listSql,
                r => new AdminKullaniciSatirViewModel
                {
                    KullaniciId = r.GetInt32(0),
                    AdSoyad = r.GetString(1),
                    IsletmeAdi = r.GetStringOrNull(2) ?? string.Empty,
                    KullaniciAdi = r.GetString(3),
                    Eposta = r.GetString(4),
                    Telefon = r.GetStringOrNull(5) ?? string.Empty,
                    RolAdi = r.GetString(6),
                    AktifMi = r.GetBoolean(7),
                    OlusturmaTarihi = r.GetDateTime(8)
                },
                listeParametreleri.ToArray());

            return (satirlar, toplamKayit);
        }

        /// <inheritdoc />
        public Task<int> DurumDegistirAsync(int kullaniciId)
        {
            const string sql = @"
                UPDATE Kullanicilar
                SET AktifMi = CASE WHEN AktifMi = 1 THEN 0 ELSE 1 END
                WHERE KullaniciId = @Id";

            return _db.ExecuteNonQueryAsync(sql, new SqlParameter("@Id", kullaniciId));
        }

        /// <inheritdoc />
        public Task<AdminKullaniciFormViewModel?> GetirAsync(int kullaniciId)
        {
            const string sql = @"
                SELECT KullaniciId, KullaniciAdi, AdSoyad, IsletmeAdi, Eposta, Telefon, RolId, AktifMi
                FROM Kullanicilar
                WHERE KullaniciId = @Id";

            return _db.QueryFirstOrDefaultAsync(
                sql,
                r => new AdminKullaniciFormViewModel
                {
                    KullaniciId = r.GetInt32(0),
                    KullaniciAdi = r.GetString(1),
                    AdSoyad = r.GetString(2),
                    IsletmeAdi = r.GetStringOrNull(3) ?? string.Empty,
                    Eposta = r.GetString(4),
                    Telefon = r.GetStringOrNull(5),
                    RolId = r.GetInt32(6),
                    AktifMi = r.GetBoolean(7)
                },
                new SqlParameter("@Id", kullaniciId));
        }

        /// <inheritdoc />
        public Task<List<SecenekItem>> RolleriGetirAsync()
        {
            const string sql = "SELECT RolId, RolAdi FROM Roller ORDER BY RolAdi ASC";

            return _db.QueryAsync(
                sql,
                r => new SecenekItem
                {
                    Id = r.GetInt32(0),
                    Ad = r.GetString(1)
                });
        }

        /// <inheritdoc />
        public async Task<bool> RolVarMiAsync(int rolId)
        {
            const string sql = "SELECT COUNT(1) FROM Roller WHERE RolId = @RolId";
            var sonuc = await _db.ExecuteScalarAsync(sql, new SqlParameter("@RolId", rolId));
            return sonuc != null && sonuc != DBNull.Value && Convert.ToInt32(sonuc) > 0;
        }

        /// <inheritdoc />
        public Task<int> GuncelleAsync(
            int kullaniciId,
            string adSoyad,
            string isletmeAdi,
            string eposta,
            string? telefon,
            int rolId,
            bool aktifMi)
        {
            const string sql = @"
                UPDATE Kullanicilar
                SET AdSoyad = @AdSoyad,
                    IsletmeAdi = @IsletmeAdi,
                    Eposta = @Eposta,
                    Telefon = @Telefon,
                    RolId = @RolId,
                    AktifMi = @AktifMi
                WHERE KullaniciId = @Id";

            return _db.ExecuteNonQueryAsync(
                sql,
                new SqlParameter("@AdSoyad", adSoyad),
                new SqlParameter("@IsletmeAdi", isletmeAdi),
                new SqlParameter("@Eposta", eposta),
                SqlExtensions.NullableParam("@Telefon", string.IsNullOrWhiteSpace(telefon) ? null : telefon),
                new SqlParameter("@RolId", rolId),
                new SqlParameter("@AktifMi", aktifMi),
                new SqlParameter("@Id", kullaniciId));
        }
    }
}
