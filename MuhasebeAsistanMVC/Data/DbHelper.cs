using Microsoft.Data.SqlClient;

namespace MuhasebeAsistanMVC.Data
{
    /// <summary>
    /// Veritabanı erişiminin tek giriş noktası (ADO.NET sarmalayıcısı).
    /// Repository sınıfları SQL'i çalıştırmak için bu arayüzü kullanır; böylece bağlantı açma/kapatma
    /// ve parametre ekleme gibi tekrar eden kodlar tek yerde toplanır.
    /// </summary>
    public interface IDbHelper
    {
        /// <summary>Her çağrıda yeni (henüz açılmamış) bir bağlantı üretir. Bağlantıyı kullanan kod kapatmaktan sorumludur (<c>using</c>).</summary>
        SqlConnection GetConnection();

        /// <summary>INSERT / UPDATE / DELETE çalıştırır ve etkilenen satır sayısını döner.</summary>
        Task<int> ExecuteNonQueryAsync(string sql, params SqlParameter[] parameters);

        /// <summary>Tek değer döndüren sorguyu (COUNT, SELECT TOP 1 vb.) çalıştırır; sonuç yoksa <c>null</c> döner.</summary>
        Task<object?> ExecuteScalarAsync(string sql, params SqlParameter[] parameters);

        /// <summary>
        /// SELECT çalıştırır ve her satırı <paramref name="map"/> ile nesneye çevirip liste olarak döner.
        /// </summary>
        /// <param name="map">Okuyucunun o anki satırından nesne üreten fonksiyon (içinde await kullanılmaz).</param>
        Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters);

        /// <summary>SELECT çalıştırır ve yalnızca ilk satırı nesneye çevirir; satır yoksa <c>default</c> döner.</summary>
        Task<T?> QueryFirstOrDefaultAsync<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters);
    }

    /// <summary>
    /// <see cref="IDbHelper"/> uygulaması. Bağlantı dizesini <c>appsettings.json</c> içindeki
    /// <c>ConnectionStrings:DefaultConnection</c> anahtarından okur.
    /// </summary>
    public class DbHelper : IDbHelper
    {
        private readonly string _connectionString;

        public DbHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("DefaultConnection bağlantı dizesi bulunamadı.");
        }

        public SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        public async Task<int> ExecuteNonQueryAsync(string sql, params SqlParameter[] parameters)
        {
            using var conn = GetConnection();
            using var cmd = KomutOlustur(sql, conn, parameters);

            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<object?> ExecuteScalarAsync(string sql, params SqlParameter[] parameters)
        {
            using var conn = GetConnection();
            using var cmd = KomutOlustur(sql, conn, parameters);

            await conn.OpenAsync();
            return await cmd.ExecuteScalarAsync();
        }

        public async Task<List<T>> QueryAsync<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters)
        {
            var liste = new List<T>();

            using var conn = GetConnection();
            using var cmd = KomutOlustur(sql, conn, parameters);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                liste.Add(map(reader));

            return liste;
        }

        public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters)
        {
            using var conn = GetConnection();
            using var cmd = KomutOlustur(sql, conn, parameters);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();
            return await reader.ReadAsync() ? map(reader) : default;
        }

        /// <summary>SQL metnini ve parametreleri tek bir <see cref="SqlCommand"/> içinde birleştirir.</summary>
        private static SqlCommand KomutOlustur(string sql, SqlConnection conn, SqlParameter[]? parameters)
        {
            var cmd = new SqlCommand(sql, conn);
            if (parameters is { Length: > 0 })
                cmd.Parameters.AddRange(parameters);
            return cmd;
        }
    }
}