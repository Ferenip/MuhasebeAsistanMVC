using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IIslemRepository"/> uygulaması. Yalnızca SQL içerir; doğrulama ve mesajlar servis katmanındadır.
    /// </summary>
    public class IslemRepository : IIslemRepository
    {
        private readonly IDbHelper _db;

        public IslemRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public async Task<(List<IslemListeSatirViewModel> Satirlar, int ToplamKayit, decimal ToplamGelir, decimal ToplamGider)> ListeGetirAsync(
            int kullaniciId, string? arama, string? tur, int? kategoriId,
            DateTime? baslangicTarihi, DateTime? bitisTarihi,
            string sirala, int sayfa, int sayfaBoyutu)
        {
            // 1) Filtreyi kur. Kullanıcıdan gelen hiçbir değer SQL metnine eklenmez; hepsi parametredir.
            //    KullaniciId koşulu her zaman ilk koşuldur (başkasının kaydı listelenemesin).
            var filtre = new SorguFiltresi("f.KullaniciId = @KullaniciId", "@KullaniciId", kullaniciId);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                filtre.Ekle(
                    "(f.Aciklama LIKE @Arama OR f.FaturaNo LIKE @Arama OR c.CariAdi LIKE @Arama OR k.KategoriAdi LIKE @Arama)",
                    "@Arama", $"%{arama.Trim()}%");
            }

            // Tür filtresi yalnızca bilinen iki değerle çalışır; başka bir şey gelirse sessizce yok sayılır.
            if (tur == IslemTurleri.Gelir || tur == IslemTurleri.Gider)
                filtre.Ekle("f.IslemTuru = @Tur", "@Tur", tur!);

            if (kategoriId.HasValue && kategoriId.Value > 0)
                filtre.Ekle("f.KategoriId = @KategoriId", "@KategoriId", kategoriId.Value);

            if (baslangicTarihi.HasValue)
                filtre.Ekle("f.IslemTarihi >= @Baslangic", "@Baslangic", baslangicTarihi.Value.Date);

            if (bitisTarihi.HasValue)
                filtre.Ekle("f.IslemTarihi <= @Bitis", "@Bitis", bitisTarihi.Value.Date);

            // 2) ORDER BY kullanıcı girdisiyle birleştirilmez; yalnızca bu sabit beyaz listeden seçilir.
            string orderBy = sirala switch
            {
                "tarih_asc" => "ORDER BY f.IslemTarihi ASC, f.IslemId ASC",
                "tutar_desc" => "ORDER BY f.Tutar DESC",
                "tutar_asc" => "ORDER BY f.Tutar ASC",
                _ => "ORDER BY f.IslemTarihi DESC, f.IslemId DESC"
            };

            // 3) Filtreye uyan kayıt sayısı ve toplam gelir/gider (sayfalamadan bağımsız, tüm filtreli sonuç üzerinden).
            string ozetSql = $@"
                SELECT COUNT(1),
                       ISNULL(SUM(CASE WHEN f.IslemTuru = N'Gelir' THEN f.Tutar ELSE 0 END), 0),
                       ISNULL(SUM(CASE WHEN f.IslemTuru = N'Gider' THEN f.Tutar ELSE 0 END), 0)
                FROM FinansalIslemler f
                INNER JOIN Kategoriler k ON f.KategoriId = k.KategoriId
                LEFT JOIN CariHesaplar c ON f.CariId = c.CariId
                {filtre.WhereSql}";

            var ozet = await _db.QueryFirstOrDefaultAsync(
                ozetSql,
                r => (Sayi: r.GetInt32(0), Gelir: r.GetDecimal(1), Gider: r.GetDecimal(2)),
                filtre.Parametreler());

            // 4) Yalnızca istenen sayfanın satırları.
            string listeSql = $@"
                SELECT f.IslemId, f.IslemTarihi, f.IslemTuru, k.KategoriAdi, c.CariAdi, f.Tutar, f.FaturaNo, f.Aciklama
                FROM FinansalIslemler f
                INNER JOIN Kategoriler k ON f.KategoriId = k.KategoriId
                LEFT JOIN CariHesaplar c ON f.CariId = c.CariId
                {filtre.WhereSql}
                {orderBy}
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            // Parametre nesneleri tek komutta kullanılabildiği için filtre parametreleri yeniden üretilir.
            var listeParametreleri = filtre.Parametreler().ToList();
            listeParametreleri.Add(new SqlParameter("@Offset", (sayfa - 1) * sayfaBoyutu));
            listeParametreleri.Add(new SqlParameter("@PageSize", sayfaBoyutu));

            var satirlar = await _db.QueryAsync(listeSql, SatirOlustur, listeParametreleri.ToArray());

            return (satirlar, ozet.Sayi, ozet.Gelir, ozet.Gider);
        }

        /// <inheritdoc />
        public Task<IslemFormViewModel?> GetirAsync(int islemId, int kullaniciId)
        {
            // IslemId tek başına yetmez; KullaniciId şartı başkasının kaydını açmayı engeller (IDOR).
            const string sql = @"
                SELECT IslemId, IslemTuru, KategoriId, CariId, Tutar, IslemTarihi, FaturaNo, Aciklama
                FROM FinansalIslemler
                WHERE IslemId = @IslemId AND KullaniciId = @KullaniciId";

            return _db.QueryFirstOrDefaultAsync(sql,
                r => new IslemFormViewModel
                {
                    IslemId = r.GetInt32(0),
                    IslemTuru = r.GetString(1),
                    KategoriId = r.GetInt32(2),
                    CariId = r.GetInt32OrNull(3),
                    Tutar = r.GetDecimal(4),
                    IslemTarihi = r.GetDateTime(5),
                    FaturaNo = r.GetStringOrNull(6),
                    Aciklama = r.GetStringOrNull(7)
                },
                new SqlParameter("@IslemId", islemId),
                new SqlParameter("@KullaniciId", kullaniciId));
        }

        /// <inheritdoc />
        public async Task EkleAsync(int kullaniciId, IslemFormViewModel model)
        {
            const string sql = @"
                INSERT INTO FinansalIslemler (KullaniciId, KategoriId, CariId, IslemTuru, Tutar, IslemTarihi, FaturaNo, Aciklama)
                VALUES (@KullaniciId, @KategoriId, @CariId, @IslemTuru, @Tutar, @IslemTarihi, @FaturaNo, @Aciklama)";

            await _db.ExecuteNonQueryAsync(sql,
                new SqlParameter("@KullaniciId", kullaniciId),
                new SqlParameter("@KategoriId", model.KategoriId),
                SqlExtensions.NullableParam("@CariId", model.CariId),
                new SqlParameter("@IslemTuru", model.IslemTuru),
                new SqlParameter("@Tutar", model.Tutar),
                new SqlParameter("@IslemTarihi", model.IslemTarihi.Date),
                SqlExtensions.NullableParam("@FaturaNo", model.FaturaNo),
                SqlExtensions.NullableParam("@Aciklama", model.Aciklama));
        }

        /// <inheritdoc />
        public async Task<bool> GuncelleAsync(int kullaniciId, IslemFormViewModel model)
        {
            // WHERE içindeki KullaniciId şartı: başkasının IslemId'si gönderilse bile hiçbir satır etkilenmez.
            const string sql = @"
                UPDATE FinansalIslemler
                SET KategoriId = @KategoriId, CariId = @CariId, IslemTuru = @IslemTuru,
                    Tutar = @Tutar, IslemTarihi = @IslemTarihi, FaturaNo = @FaturaNo, Aciklama = @Aciklama
                WHERE IslemId = @IslemId AND KullaniciId = @KullaniciId";

            int etkilenen = await _db.ExecuteNonQueryAsync(sql,
                new SqlParameter("@KategoriId", model.KategoriId),
                SqlExtensions.NullableParam("@CariId", model.CariId),
                new SqlParameter("@IslemTuru", model.IslemTuru),
                new SqlParameter("@Tutar", model.Tutar),
                new SqlParameter("@IslemTarihi", model.IslemTarihi.Date),
                SqlExtensions.NullableParam("@FaturaNo", model.FaturaNo),
                SqlExtensions.NullableParam("@Aciklama", model.Aciklama),
                new SqlParameter("@IslemId", model.IslemId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return etkilenen > 0;
        }

        /// <inheritdoc />
        public async Task<bool> SilAsync(int islemId, int kullaniciId)
        {
            int silinen = await _db.ExecuteNonQueryAsync(
                "DELETE FROM FinansalIslemler WHERE IslemId = @IslemId AND KullaniciId = @KullaniciId",
                new SqlParameter("@IslemId", islemId),
                new SqlParameter("@KullaniciId", kullaniciId));

            return silinen > 0;
        }

        /// <summary>
        /// Liste satırı kolon sırası: IslemId, IslemTarihi, IslemTuru, KategoriAdi, CariAdi, Tutar, FaturaNo, Aciklama.
        /// İşlem listesi ve dashboard'daki "son işlemler" aynı satır modelini kullandığı için tek yerde tutulur
        /// (<see cref="PanelRepository"/> da bunu çağırır).
        /// </summary>
        internal static IslemListeSatirViewModel SatirOlustur(SqlDataReader r) => new()
        {
            IslemId = r.GetInt32(0),
            IslemTarihi = r.GetDateTime(1),
            IslemTuru = r.GetString(2),
            KategoriAdi = r.GetString(3),
            CariAdi = r.GetStringOrNull(4),
            Tutar = r.GetDecimal(5),
            FaturaNo = r.GetStringOrNull(6),
            Aciklama = r.GetStringOrNull(7)
        };
    }
}
