using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.ViewModels;
using Microsoft.Data.SqlClient;

namespace MuhasebeAsistanMVC.Repositories
{
    /// <summary>
    /// <see cref="IKategoriRepository"/> uygulaması: kullanıcı tarafının ihtiyaç duyduğu kategori sorguları.
    /// </summary>
    public class KategoriRepository : IKategoriRepository
    {
        private readonly IDbHelper _db;

        public KategoriRepository(IDbHelper db)
        {
            _db = db;
        }

        /// <inheritdoc />
        public Task<List<SecenekItem>> AktifSecenekleriGetirAsync()
        {
            // Pasif kategoriler yeni işlemde seçilemesin diye AktifMi = 1 şartı var.
            return _db.QueryAsync(
                "SELECT KategoriId, KategoriAdi, Tur FROM Kategoriler WHERE AktifMi = 1 ORDER BY Tur, KategoriAdi",
                r => new SecenekItem { Id = r.GetInt32(0), Ad = r.GetString(1), EkBilgi = r.GetString(2) });
        }

        /// <inheritdoc />
        public async Task<bool> TurIleUyumluVeAktifMiAsync(int kategoriId, string tur)
        {
            // Kategorinin türü (Tur) işlem türüyle aynı olmalı: Gelir işlemine Gider kategorisi bağlanamaz.
            var sayi = Convert.ToInt32(await _db.ExecuteScalarAsync(
                "SELECT COUNT(1) FROM Kategoriler WHERE KategoriId = @KategoriId AND Tur = @Tur AND AktifMi = 1",
                new SqlParameter("@KategoriId", kategoriId),
                new SqlParameter("@Tur", tur)));

            return sayi > 0;
        }
    }
}
