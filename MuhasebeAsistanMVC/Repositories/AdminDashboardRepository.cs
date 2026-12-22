using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IAdminDashboardRepository"/> uygulaması: yönetim paneli özet ekranının SQL sorgularını yürütür.
    /// Yalnızca sistem genelindeki toplu/anonim sayıları okur; kullanıcıların mali tutarlarını veya asistan
    /// konuşma içeriklerini hiçbir zaman sorgulamaz.
    /// </summary>
    public class AdminDashboardRepository : IAdminDashboardRepository
    {
        private readonly IDbHelper _db;

        public AdminDashboardRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<(int Toplam, int Aktif, int Pasif)> KullaniciSayilariGetirAsync()
        {
            // Yalnızca normal işletme hesapları sayılır; yönetici hesapları metrikleri şişirmesin diye hariç tutulur.
            const string sql = @"
                SELECT
                    COUNT(1),
                    ISNULL(SUM(CASE WHEN k.AktifMi = 1 THEN 1 ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN k.AktifMi = 0 THEN 1 ELSE 0 END), 0)
                FROM Kullanicilar k
                INNER JOIN Roller r ON k.RolId = r.RolId
                WHERE r.RolAdi = N'Kullanici'";

            return await _db.QueryFirstOrDefaultAsync(
                sql,
                r => (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2)));
        }

        /// <inheritdoc />
        public async Task<(int Toplam, int Aktif)> KategoriSayilariGetirAsync()
        {
            const string sql = @"
                SELECT COUNT(1), ISNULL(SUM(CASE WHEN AktifMi = 1 THEN 1 ELSE 0 END), 0)
                FROM Kategoriler";

            return await _db.QueryFirstOrDefaultAsync(
                sql,
                r => (r.GetInt32(0), r.GetInt32(1)));
        }

        /// <inheritdoc />
        public async Task<int> ToplamIslemAdediGetirAsync()
        {
            var sonuc = await _db.ExecuteScalarAsync("SELECT COUNT(1) FROM FinansalIslemler");
            return Convert.ToInt32(sonuc ?? 0);
        }

        /// <inheritdoc />
        public async Task<int> ToplamAsistanSorgusuGetirAsync()
        {
            var sonuc = await _db.ExecuteScalarAsync("SELECT COUNT(1) FROM AsistanGecmisi");
            return Convert.ToInt32(sonuc ?? 0);
        }

        /// <inheritdoc />
        public async Task<Dictionary<(int Yil, int Ay), int>> AylikKayitSayilariGetirAsync(DateTime baslangic)
        {
            // Belirlenen başlangıç tarihinden bugüne kadar ay bazında yeni işletme kayıtlarını gruplar.
            const string sql = @"
                SELECT YEAR(k.OlusturmaTarihi), MONTH(k.OlusturmaTarihi), COUNT(1)
                FROM Kullanicilar k
                INNER JOIN Roller r ON k.RolId = r.RolId
                WHERE r.RolAdi = N'Kullanici' AND k.OlusturmaTarihi >= @Baslangic
                GROUP BY YEAR(k.OlusturmaTarihi), MONTH(k.OlusturmaTarihi)";

            var satirlar = await _db.QueryAsync(
                sql,
                r => (Yil: r.GetInt32(0), Ay: r.GetInt32(1), Adet: r.GetInt32(2)),
                new SqlParameter("@Baslangic", baslangic));

            return satirlar.ToDictionary(x => (x.Yil, x.Ay), x => x.Adet);
        }

        /// <inheritdoc />
        public Task<List<AdminKullaniciSatirViewModel>> SonKayitlarGetirAsync(int adet)
        {
            // En son kayıt olan işletmeleri yeniden eskiye çeker; aynı tarihte kayıt varsa Id ile kararlı sıralanır.
            const string sql = @"
                SELECT TOP (@Adet)
                    k.KullaniciId, k.AdSoyad, k.IsletmeAdi, k.KullaniciAdi,
                    k.Eposta, k.Telefon, r.RolAdi, k.AktifMi, k.OlusturmaTarihi
                FROM Kullanicilar k
                INNER JOIN Roller r ON k.RolId = r.RolId
                WHERE r.RolAdi = N'Kullanici'
                ORDER BY k.OlusturmaTarihi DESC, k.KullaniciId DESC";

            return _db.QueryAsync(
                sql,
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
                new SqlParameter("@Adet", adet));
        }
    }
}
