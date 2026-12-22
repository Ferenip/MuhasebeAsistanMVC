using Microsoft.Data.SqlClient;
using MuhasebeAsistanMVC.Services;

namespace MuhasebeAsistanMVC.Data
{
    /// <summary>
    /// Uygulama açılışında veritabanı şema uyumunu ve demo hesap şifrelerini hazırlayan başlangıç yardımcısı.
    /// <c>Program.cs</c> açılış hattındaki <c>VeritabaniniHazirlaAsync</c> tarafından Scoped olarak çalıştırılır.
    /// </summary>
    public class DatabaseInitializer
    {
        private readonly IDbHelper _db;
        private readonly ISifrePolitikasiService _sifreService;

        public DatabaseInitializer(IDbHelper db, ISifrePolitikasiService sifreService)
        {
            _db = db;
            _sifreService = sifreService;
        }

        /// <summary>
        /// <c>DogrulamaKodlari.Kod</c> kolonunun SHA-256 hex hash'ini (64 karakter) saklayacak genişlikte olduğunu güvenceye alır.
        /// Eski kurulumlarda kolon 6 karakterlik düz kod için dar açılmışsa otomatik olarak <c>NVARCHAR(64)</c>'e genişletir.
        /// </summary>
        public async Task DogrulamaKoduKolonunuGuvenceyeAlAsync()
        {
            try
            {
                using var conn = _db.GetConnection();
                await conn.OpenAsync();

                int? maxLength = null;
                bool nullable = false;

                // sys.columns tablosundan mevcut kolon uzunluğu ve NULL izni okunur
                const string bilgiSql = @"
                    SELECT c.max_length, c.is_nullable
                    FROM sys.columns c
                    WHERE c.object_id = OBJECT_ID(N'dbo.DogrulamaKodlari') AND c.name = N'Kod'";

                using (var cmd = new SqlCommand(bilgiSql, conn))
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    if (await r.ReadAsync())
                    {
                        maxLength = Convert.ToInt32(r.GetValue(0));
                        nullable = r.GetBoolean(1);
                    }
                }

                // SQL Server'da NVARCHAR uzunluğu bayt cinsindendir: NVARCHAR(64) = 128 bayt, -1 = MAX
                if (maxLength.HasValue && maxLength.Value != -1 && maxLength.Value < 128)
                {
                    string alterSql = $"ALTER TABLE dbo.DogrulamaKodlari ALTER COLUMN Kod NVARCHAR(64) {(nullable ? "NULL" : "NOT NULL")}";
                    using var alter = new SqlCommand(alterSql, conn);
                    await alter.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                // Veritabanı yetkisi ALTER'a izin vermese bile uygulama ayağa kalkmaya devam etsin; uyarıyı konsola yaz
                Console.Error.WriteLine($"[UYARI] DogrulamaKodlari.Kod kolonu NVARCHAR(64) olarak güncellenemedi: {ex.Message}");
            }
        }

        /// <summary>
        /// Seed betiğiyle <c>PENDING_HASH</c> yer tutucusuyla eklenmiş demo hesapların (<c>admin</c>, <c>ahmet</c>)
        /// şifrelerini bir defaya mahsus PBKDF2 + Salt ile hashleyip kaydeder.
        /// </summary>
        public async Task DemoSifreleriHashleAsync()
        {
            // Demo giriş bilgileri:
            // admin -> Admin123!
            // ahmet -> Ahmet123!
            var demoHesaplar = new Dictionary<string, string>
            {
                { "admin", "Admin123!" },
                { "ahmet", "Ahmet123!" }
            };

            // Yalnızca henüz hashlenmemiş (PENDING_HASH) kayıtlar güncellenir; kullanıcı şifresini değiştirdiyse dokunulmaz
            const string sql = @"
                UPDATE Kullanicilar
                SET SifreHash = @SifreHash
                WHERE KullaniciAdi = @KullaniciAdi AND SifreHash = N'PENDING_HASH'";

            foreach (var hesap in demoHesaplar)
            {
                string hash = _sifreService.HashOlustur(hesap.Key, hesap.Value);
                await _db.ExecuteNonQueryAsync(sql,
                    new SqlParameter("@SifreHash", hash),
                    new SqlParameter("@KullaniciAdi", hesap.Key));
            }
        }
    }
}
