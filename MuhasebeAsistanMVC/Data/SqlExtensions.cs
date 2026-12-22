using Microsoft.Data.SqlClient;

namespace MuhasebeAsistanMVC.Data
{
    /// <summary>
    /// ADO.NET kodunda sürekli tekrar eden küçük işleri (NULL okuma, NULL parametre yazma) tek yere toplar.
    /// </summary>
    public static class SqlExtensions
    {
        /// <summary>Kolon NULL ise <c>null</c>, değilse metni döner.</summary>
        public static string? GetStringOrNull(this SqlDataReader reader, int ordinal)
            => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

        /// <summary>Kolon NULL ise <c>null</c>, değilse tam sayıyı döner.</summary>
        public static int? GetInt32OrNull(this SqlDataReader reader, int ordinal)
            => reader.IsDBNull(ordinal) ? null : reader.GetInt32(ordinal);

        /// <summary>
        /// Değer <c>null</c> ise veritabanına <c>DBNull</c> olarak yazılacak bir parametre üretir.
        /// Metin değerlerinde başındaki/sonundaki boşluklar da temizlenir.
        /// </summary>
        public static SqlParameter NullableParam(string name, object? value)
        {
            object? temiz = value is string s ? s.Trim() : value;
            return new SqlParameter(name, temiz ?? DBNull.Value);
        }
    }

    /// <summary>
    /// Liste sorgularında filtreleri adım adım biriktirip güvenli bir <c>WHERE</c> cümlesi üretir.
    /// Kullanıcıdan gelen değerler asla SQL metnine eklenmez; yalnızca parametre olarak taşınır (SQL Injection koruması).
    /// </summary>
    public sealed class SorguFiltresi
    {
        private readonly List<string> _kosullar = new();
        private readonly List<(string Ad, object Deger)> _parametreler = new();

        /// <param name="ilkKosul">Her sorguda bulunması gereken sabit koşul (örn. <c>c.KullaniciId = @KullaniciId</c>).</param>
        /// <param name="ilkParametreAdi">İlk koşuldaki parametrenin adı.</param>
        /// <param name="ilkParametreDegeri">İlk koşuldaki parametrenin değeri.</param>
        public SorguFiltresi(string ilkKosul, string ilkParametreAdi, object ilkParametreDegeri)
        {
            _kosullar.Add(ilkKosul);
            _parametreler.Add((ilkParametreAdi, ilkParametreDegeri));
        }

        /// <summary>Parametresi olmayan sabit bir koşul ekler (örn. <c>h.OdendiMi = 0</c>).</summary>
        public SorguFiltresi Ekle(string kosul)
        {
            _kosullar.Add(kosul);
            return this;
        }

        /// <summary>Parametreli bir koşul ekler.</summary>
        public SorguFiltresi Ekle(string kosul, string parametreAdi, object parametreDegeri)
        {
            _kosullar.Add(kosul);
            _parametreler.Add((parametreAdi, parametreDegeri));
            return this;
        }

        /// <summary>Biriktirilen koşulların <c>WHERE ... AND ...</c> halini döner.</summary>
        public string WhereSql => "WHERE " + string.Join(" AND ", _kosullar);

        /// <summary>
        /// Her çağrıda yeni <see cref="SqlParameter"/> nesneleri üretir. Bir parametre nesnesi yalnızca tek bir
        /// komutta kullanılabildiği için, aynı filtre hem COUNT hem liste sorgusunda kullanılacaksa her seferinde bu metot çağrılmalıdır.
        /// </summary>
        public SqlParameter[] Parametreler()
            => _parametreler.Select(p => new SqlParameter(p.Ad, p.Deger)).ToArray();
    }
}

