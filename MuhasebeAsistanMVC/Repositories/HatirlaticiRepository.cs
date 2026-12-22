using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IHatirlaticiRepository"/> uygulaması: <c>OdemeHatirlaticilar</c> tablosuna ait tüm SQL sorguları burada toplanır.
    /// İş kuralları (cari sahiplik kontrolü, e-posta gönderimi, kullanıcı mesajları) servis katmanına bırakılır.
    /// </summary>
    public class HatirlaticiRepository : IHatirlaticiRepository
    {
        private readonly IDbHelper _db;

        public HatirlaticiRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<HatirlaticiOzet> OzetGetirAsync(int kullaniciId)
        {
            // Özet kartları aktif sayfadaki filtrelerden bağımsız olarak kullanıcının tüm borçlarını özetler.
            const string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN OdendiMi = 0 THEN Tutar ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN OdendiMi = 0 AND SonOdemeTarihi < CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END), 0),
                    ISNULL(SUM(CASE WHEN OdendiMi = 0 AND SonOdemeTarihi >= CAST(GETDATE() AS DATE) AND CAST(GETDATE() AS DATE) >= DATEADD(DAY, -KacGunOnceBildir, SonOdemeTarihi) THEN 1 ELSE 0 END), 0)
                FROM OdemeHatirlaticilar
                WHERE KullaniciId = @KullaniciId";

            var ozet = await _db.QueryFirstOrDefaultAsync(sql,
                r => new HatirlaticiOzet(r.GetDecimal(0), r.GetInt32(1), r.GetInt32(2)),
                new SqlParameter("@KullaniciId", kullaniciId));

            return ozet ?? new HatirlaticiOzet(0m, 0, 0);
        }

        /// <inheritdoc />
        public async Task<(List<HatirlaticiListeSatirViewModel> Satirlar, int ToplamKayit)> ListeGetirAsync(
            int kullaniciId, string? arama, string? durum, string sirala, int sayfa, int sayfaBoyutu)
        {
            // 1) Dinamik WHERE: yalnızca kullanıcıya ait kayıtlar getirilir; serbest metin parametre olarak bağlanır.
            var filtre = new SorguFiltresi("h.KullaniciId = @KullaniciId", "@KullaniciId", kullaniciId);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                filtre.Ekle(
                    "(h.Baslik LIKE @Arama OR h.Aciklama LIKE @Arama OR c.CariAdi LIKE @Arama)",
                    "@Arama", $"%{arama.Trim()}%");
            }

            // Durum filtresi sabit değerlerle eşleştirilir; tanımsız değerler filtresiz (Tümü) gibi davranır.
            switch (durum)
            {
                case "Bekliyor":
                    filtre.Ekle("h.OdendiMi = 0");
                    break;
                case "Odendi":
                    filtre.Ekle("h.OdendiMi = 1");
                    break;
                case "Geciken":
                    filtre.Ekle("h.OdendiMi = 0 AND h.SonOdemeTarihi < CAST(GETDATE() AS DATE)");
                    break;
                case "Yaklasan":
                    filtre.Ekle("h.OdendiMi = 0 AND h.SonOdemeTarihi >= CAST(GETDATE() AS DATE) AND CAST(GETDATE() AS DATE) >= DATEADD(DAY, -h.KacGunOnceBildir, h.SonOdemeTarihi)");
                    break;
            }

            // 2) SQL Injection koruması: sıralama ifadeleri sabit beyaz listeden seçilir; ödenmemişler daima üstte kalır.
            string orderBy = sirala switch
            {
                "vade_desc" => "ORDER BY h.OdendiMi ASC, h.SonOdemeTarihi DESC",
                "tutar_desc" => "ORDER BY h.OdendiMi ASC, h.Tutar DESC",
                "tutar_asc" => "ORDER BY h.OdendiMi ASC, h.Tutar ASC",
                _ => "ORDER BY h.OdendiMi ASC, h.SonOdemeTarihi ASC"
            };

            // 3) Filtreli toplam kayıt sayısı (sayfalama hesaplaması için)
            string countSql = $@"
                SELECT COUNT(1)
                FROM OdemeHatirlaticilar h
                LEFT JOIN CariHesaplar c ON h.CariId = c.CariId
                {filtre.WhereSql}";

            int toplam = Convert.ToInt32(await _db.ExecuteScalarAsync(countSql, filtre.Parametreler()) ?? 0);

            // 4) Sayfalanmış hatırlatıcı listesi (opsiyonel cari adı LEFT JOIN ile eklenir)
            string listSql = $@"
                SELECT h.HatirlaticiId, h.Baslik, c.CariAdi, h.Tutar, h.SonOdemeTarihi,
                       h.KacGunOnceBildir, h.OdendiMi, h.MailGonderildiMi, h.Aciklama
                FROM OdemeHatirlaticilar h
                LEFT JOIN CariHesaplar c ON h.CariId = c.CariId
                {filtre.WhereSql}
                {orderBy}
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            // SqlParameter nesneleri tek komutta kullanılabildiği için filtre parametreleri yeniden oluşturulur.
            var listeParametreleri = filtre.Parametreler().ToList();
            listeParametreleri.Add(new SqlParameter("@Offset", (sayfa - 1) * sayfaBoyutu));
            listeParametreleri.Add(new SqlParameter("@PageSize", sayfaBoyutu));

            var satirlar = await _db.QueryAsync(listSql, r => new HatirlaticiListeSatirViewModel
            {
                HatirlaticiId = r.GetInt32(0),
                Baslik = r.GetString(1),
                CariAdi = r.GetStringOrNull(2),
                Tutar = r.GetDecimal(3),
                SonOdemeTarihi = r.GetDateTime(4),
                KacGunOnceBildir = r.GetInt32(5),
                OdendiMi = r.GetBoolean(6),
                MailGonderildiMi = r.GetBoolean(7),
                Aciklama = r.GetStringOrNull(8)
            }, listeParametreleri.ToArray());

            return (satirlar, toplam);
        }

        /// <inheritdoc />
        public Task<HatirlaticiFormViewModel?> GetirAsync(int hatirlaticiId, int kullaniciId)
        {
            const string sql = @"
                SELECT HatirlaticiId, Baslik, CariId, Tutar, SonOdemeTarihi, KacGunOnceBildir, Aciklama
                FROM OdemeHatirlaticilar
                WHERE HatirlaticiId = @Id AND KullaniciId = @KullaniciId";

            return _db.QueryFirstOrDefaultAsync(sql, r => new HatirlaticiFormViewModel
            {
                HatirlaticiId = r.GetInt32(0),
                Baslik = r.GetString(1),
                CariId = r.GetInt32OrNull(2),
                Tutar = r.GetDecimal(3),
                SonOdemeTarihi = r.GetDateTime(4),
                KacGunOnceBildir = r.GetInt32(5),
                Aciklama = r.GetStringOrNull(6)
            },
            new SqlParameter("@Id", hatirlaticiId),
            new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public Task EkleAsync(int kullaniciId, HatirlaticiFormViewModel model)
        {
            const string sql = @"
                INSERT INTO OdemeHatirlaticilar
                    (KullaniciId, CariId, Baslik, Tutar, SonOdemeTarihi, KacGunOnceBildir, OdendiMi, MailGonderildiMi, Aciklama)
                VALUES
                    (@KullaniciId, @CariId, @Baslik, @Tutar, @SonOdemeTarihi, @KacGunOnceBildir, 0, 0, @Aciklama)";

            return _db.ExecuteNonQueryAsync(sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                SqlExtensions.NullableParam("@CariId", model.CariId),
                SqlExtensions.NullableParam("@Baslik", model.Baslik),
                new SqlParameter("@Tutar", model.Tutar),
                new SqlParameter("@SonOdemeTarihi", model.SonOdemeTarihi.Date),
                new SqlParameter("@KacGunOnceBildir", model.KacGunOnceBildir),
                SqlExtensions.NullableParam("@Aciklama", model.Aciklama));
        }

        /// <inheritdoc />
        public async Task<bool> GuncelleAsync(int kullaniciId, HatirlaticiFormViewModel model)
        {
            // Vade tarihi veya bildirim günü güncellendiğinde yeni tarihe göre tekrar mail atılabilmesi için
            // ödenmemiş kayıtlarda MailGonderildiMi sıfırlanır.
            const string sql = @"
                UPDATE OdemeHatirlaticilar
                SET CariId = @CariId, Baslik = @Baslik, Tutar = @Tutar,
                    SonOdemeTarihi = @SonOdemeTarihi, KacGunOnceBildir = @KacGunOnceBildir,
                    MailGonderildiMi = CASE WHEN OdendiMi = 0 THEN 0 ELSE MailGonderildiMi END,
                    Aciklama = @Aciklama
                WHERE HatirlaticiId = @Id AND KullaniciId = @KullaniciId";

            int etkilenen = await _db.ExecuteNonQueryAsync(sql,
                SqlExtensions.NullableParam("@CariId", model.CariId),
                SqlExtensions.NullableParam("@Baslik", model.Baslik),
                new SqlParameter("@Tutar", model.Tutar),
                new SqlParameter("@SonOdemeTarihi", model.SonOdemeTarihi.Date),
                new SqlParameter("@KacGunOnceBildir", model.KacGunOnceBildir),
                SqlExtensions.NullableParam("@Aciklama", model.Aciklama),
                new SqlParameter("@Id", model.HatirlaticiId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return etkilenen > 0;
        }

        /// <inheritdoc />
        public async Task<bool> OdendiIsaretleAsync(int hatirlaticiId, int kullaniciId)
        {
            int etkilenen = await _db.ExecuteNonQueryAsync(
                "UPDATE OdemeHatirlaticilar SET OdendiMi = 1 WHERE HatirlaticiId = @Id AND KullaniciId = @KullaniciId",
                new SqlParameter("@Id", hatirlaticiId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return etkilenen > 0;
        }

        /// <inheritdoc />
        public async Task<bool> SilAsync(int hatirlaticiId, int kullaniciId)
        {
            int silinen = await _db.ExecuteNonQueryAsync(
                "DELETE FROM OdemeHatirlaticilar WHERE HatirlaticiId = @Id AND KullaniciId = @KullaniciId",
                new SqlParameter("@Id", hatirlaticiId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return silinen > 0;
        }

        /// <inheritdoc />
        public async Task<int> YaklasanBildirimSayisiAsync(int kullaniciId)
        {
            // Ödenmemiş ve hatırlatma penceresine girmiş (yaklaşan + vadesi geçmiş) tüm borçları sayar.
            const string sql = @"
                SELECT COUNT(1)
                FROM OdemeHatirlaticilar
                WHERE KullaniciId = @KullaniciId
                  AND OdendiMi = 0
                  AND CAST(GETDATE() AS DATE) >= DATEADD(DAY, -KacGunOnceBildir, SonOdemeTarihi)";

            var sonuc = await _db.ExecuteScalarAsync(sql, new SqlParameter("@KullaniciId", kullaniciId));
            return Convert.ToInt32(sonuc ?? 0);
        }

        /// <inheritdoc />
        public Task<List<MailBekleyenHatirlatici>> MailGonderilecekleriGetirAsync(int kullaniciId)
        {
            // Bildirim penceresine girmiş ama henüz mail atılmamış borçları, alıcı kullanıcı bilgisiyle birlikte getirir.
            const string sql = @"
                SELECT h.HatirlaticiId, h.Baslik, h.Tutar, h.SonOdemeTarihi,
                       ISNULL(c.CariAdi, N'-') AS CariAdi,
                       k.AdSoyad, k.Eposta
                FROM OdemeHatirlaticilar h
                INNER JOIN Kullanicilar k ON h.KullaniciId = k.KullaniciId
                LEFT JOIN CariHesaplar c ON h.CariId = c.CariId
                WHERE h.KullaniciId = @KullaniciId
                  AND h.OdendiMi = 0
                  AND h.MailGonderildiMi = 0
                  AND CAST(GETDATE() AS DATE) >= DATEADD(DAY, -h.KacGunOnceBildir, h.SonOdemeTarihi)
                ORDER BY h.SonOdemeTarihi ASC";

            return _db.QueryAsync(sql, r => new MailBekleyenHatirlatici(
                HatirlaticiId: r.GetInt32(0),
                Baslik: r.GetString(1),
                Tutar: r.GetDecimal(2),
                SonOdemeTarihi: r.GetDateTime(3),
                CariAdi: r.GetString(4),
                AdSoyad: r.GetString(5),
                Eposta: r.GetString(6)
            ), new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public Task MailGonderildiIsaretleAsync(int hatirlaticiId, int kullaniciId)
        {
            const string sql = @"
                UPDATE OdemeHatirlaticilar
                SET MailGonderildiMi = 1
                WHERE HatirlaticiId = @Id AND KullaniciId = @KullaniciId";

            return _db.ExecuteNonQueryAsync(sql,
                new SqlParameter("@Id", hatirlaticiId),
                new SqlParameter("@KullaniciId", kullaniciId));
        }
    }
}
