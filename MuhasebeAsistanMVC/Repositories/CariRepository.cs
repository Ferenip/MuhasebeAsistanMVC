using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="ICariRepository"/> uygulaması: <c>CariHesaplar</c> tablosuna ait tüm SQL burada yaşar.
    /// Hiçbir iş kuralı içermez (tür doğrulama, silme engeli gibi kararlar <c>CariService</c>'indir).
    /// Her sorguda <c>KullaniciId</c> filtresi vardır; böylece bir kullanıcı başkasının carisine dokunamaz (IDOR koruması).
    /// </summary>
    public class CariRepository : ICariRepository
    {
        private readonly IDbHelper _db;

        public CariRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<(List<CariListeSatirViewModel> Satirlar, int ToplamKayit)> ListeGetirAsync(
            int kullaniciId, string? arama, string? tur, string sirala, int sayfa, int sayfaBoyutu)
        {
            // 1) Dinamik WHERE: kullanıcıdan gelen hiçbir değer SQL metnine eklenmez, hepsi parametredir.
            var filtre = new SorguFiltresi("c.KullaniciId = @KullaniciId", "@KullaniciId", kullaniciId);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                filtre.Ekle(
                    "(c.CariAdi LIKE @Arama OR c.Telefon LIKE @Arama OR c.Eposta LIKE @Arama)",
                    "@Arama", $"%{arama.Trim()}%");
            }

            // Tür değeri servis katmanında doğrulanıp gelir; boş değilse filtreye eklenir.
            if (!string.IsNullOrEmpty(tur))
                filtre.Ekle("c.CariTuru = @Tur", "@Tur", tur);

            // 2) SQL Injection koruması: sıralama kolonları sabit beyaz listeden seçilir.
            string orderBy = sirala switch
            {
                "ad_desc" => "ORDER BY c.CariAdi DESC",
                "tutar_desc" => "ORDER BY ToplamIslemTutari DESC",
                "yeni" => "ORDER BY c.CariId DESC",
                _ => "ORDER BY c.CariAdi ASC"
            };

            // 3) Filtreli toplam kayıt sayısı (sayfalama için).
            string countSql = $"SELECT COUNT(1) FROM CariHesaplar c {filtre.WhereSql}";
            int toplam = Convert.ToInt32(await _db.ExecuteScalarAsync(countSql, filtre.Parametreler()) ?? 0);

            // 4) Sayfalanmış liste: her cari için bağlı işlem sayısı ve toplam işlem tutarı da hesaplanır.
            //    JOIN'deki KullaniciId eşitliği, başka kullanıcıya ait işlemlerin yanlışlıkla toplanmasını engeller.
            string listSql = $@"
                SELECT c.CariId, c.CariAdi, c.CariTuru, c.Telefon, c.Eposta,
                       COUNT(f.IslemId) AS IslemSayisi,
                       ISNULL(SUM(f.Tutar), 0) AS ToplamIslemTutari
                FROM CariHesaplar c
                LEFT JOIN FinansalIslemler f ON c.CariId = f.CariId AND f.KullaniciId = c.KullaniciId
                {filtre.WhereSql}
                GROUP BY c.CariId, c.CariAdi, c.CariTuru, c.Telefon, c.Eposta
                {orderBy}
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            // Parametre nesneleri tek komutta kullanılabildiği için filtre parametreleri yeniden üretilir.
            var listeParametreleri = filtre.Parametreler().ToList();
            listeParametreleri.Add(new SqlParameter("@Offset", (sayfa - 1) * sayfaBoyutu));
            listeParametreleri.Add(new SqlParameter("@PageSize", sayfaBoyutu));

            var satirlar = await _db.QueryAsync(listSql, r => new CariListeSatirViewModel
            {
                CariId = r.GetInt32(0),
                CariAdi = r.GetString(1),
                CariTuru = r.GetString(2),
                Telefon = r.GetStringOrNull(3),
                Eposta = r.GetStringOrNull(4),
                IslemSayisi = r.GetInt32(5),
                ToplamIslemTutari = r.GetDecimal(6)
            }, listeParametreleri.ToArray());

            return (satirlar, toplam);
        }

        /// <inheritdoc />
        public Task<CariFormViewModel?> GetirAsync(int cariId, int kullaniciId)
        {
            const string sql = @"
                SELECT CariId, CariAdi, CariTuru, Telefon, Eposta, Adres
                FROM CariHesaplar
                WHERE CariId = @CariId AND KullaniciId = @KullaniciId";

            return _db.QueryFirstOrDefaultAsync(sql, r => new CariFormViewModel
            {
                CariId = r.GetInt32(0),
                CariAdi = r.GetString(1),
                CariTuru = r.GetString(2),
                Telefon = r.GetStringOrNull(3),
                Eposta = r.GetStringOrNull(4),
                Adres = r.GetStringOrNull(5)
            },
            new SqlParameter("@CariId", cariId),
            new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<bool> AdVarMiAsync(int kullaniciId, string cariAdi, int? haricCariId = null)
        {
            var filtre = new SorguFiltresi("KullaniciId = @KullaniciId", "@KullaniciId", kullaniciId)
                .Ekle("CariAdi = @CariAdi", "@CariAdi", cariAdi);

            // Düzenlemede kaydın kendisi "çakışma" sayılmasın diye hariç tutulur.
            if (haricCariId.HasValue)
                filtre.Ekle("CariId <> @CariId", "@CariId", haricCariId.Value);

            var adet = await _db.ExecuteScalarAsync(
                $"SELECT COUNT(1) FROM CariHesaplar {filtre.WhereSql}", filtre.Parametreler());

            return Convert.ToInt32(adet ?? 0) > 0;
        }

        /// <inheritdoc />
        public Task EkleAsync(int kullaniciId, CariFormViewModel model)
        {
            const string sql = @"
                INSERT INTO CariHesaplar (KullaniciId, CariAdi, CariTuru, Telefon, Eposta, Adres)
                VALUES (@KullaniciId, @CariAdi, @CariTuru, @Telefon, @Eposta, @Adres)";

            // NullableParam: metinleri kırpar, boş (null) değerleri DBNull olarak yazar.
            return _db.ExecuteNonQueryAsync(sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                SqlExtensions.NullableParam("@CariAdi", model.CariAdi),
                new SqlParameter("@CariTuru", model.CariTuru),
                SqlExtensions.NullableParam("@Telefon", model.Telefon),
                SqlExtensions.NullableParam("@Eposta", model.Eposta),
                SqlExtensions.NullableParam("@Adres", model.Adres));
        }

        /// <inheritdoc />
        public async Task<bool> GuncelleAsync(int kullaniciId, CariFormViewModel model)
        {
            // WHERE içindeki KullaniciId, başkasının kaydını güncellemeyi imkânsız kılar.
            const string sql = @"
                UPDATE CariHesaplar
                SET CariAdi = @CariAdi, CariTuru = @CariTuru, Telefon = @Telefon, Eposta = @Eposta, Adres = @Adres
                WHERE CariId = @CariId AND KullaniciId = @KullaniciId";

            int etkilenen = await _db.ExecuteNonQueryAsync(sql,
                SqlExtensions.NullableParam("@CariAdi", model.CariAdi),
                new SqlParameter("@CariTuru", model.CariTuru),
                SqlExtensions.NullableParam("@Telefon", model.Telefon),
                SqlExtensions.NullableParam("@Eposta", model.Eposta),
                SqlExtensions.NullableParam("@Adres", model.Adres),
                new SqlParameter("@CariId", model.CariId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return etkilenen > 0;
        }

        /// <inheritdoc />
        public async Task<bool> BagliKayitVarMiAsync(int cariId, int kullaniciId)
        {
            // Hem mali hareketler hem de ödeme hatırlatıcıları tek turda sayılır.
            const string sql = @"
                SELECT
                    (SELECT COUNT(1) FROM FinansalIslemler WHERE CariId = @CariId AND KullaniciId = @KullaniciId)
                  + (SELECT COUNT(1) FROM OdemeHatirlaticilar WHERE CariId = @CariId AND KullaniciId = @KullaniciId)";

            var adet = await _db.ExecuteScalarAsync(sql,
                new SqlParameter("@CariId", cariId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return Convert.ToInt32(adet ?? 0) > 0;
        }

        /// <inheritdoc />
        public async Task<bool> SilAsync(int cariId, int kullaniciId)
        {
            int silinen = await _db.ExecuteNonQueryAsync(
                "DELETE FROM CariHesaplar WHERE CariId = @CariId AND KullaniciId = @KullaniciId",
                new SqlParameter("@CariId", cariId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return silinen > 0;
        }

        /// <inheritdoc />
        public Task<List<SecenekItem>> SecenekleriGetirAsync(int kullaniciId)
        {
            // EkBilgi alanında cari türü (Musteri/Tedarikci) taşınır; View açılır listede bunu kullanır.
            return _db.QueryAsync(
                "SELECT CariId, CariAdi, CariTuru FROM CariHesaplar WHERE KullaniciId = @KullaniciId ORDER BY CariAdi",
                r => new SecenekItem { Id = r.GetInt32(0), Ad = r.GetString(1), EkBilgi = r.GetString(2) },
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task<bool> KullaniciyaAitMiAsync(int cariId, int kullaniciId)
        {
            var adet = await _db.ExecuteScalarAsync(
                "SELECT COUNT(1) FROM CariHesaplar WHERE CariId = @CariId AND KullaniciId = @KullaniciId",
                new SqlParameter("@CariId", cariId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return Convert.ToInt32(adet ?? 0) > 0;
        }
    }
}
