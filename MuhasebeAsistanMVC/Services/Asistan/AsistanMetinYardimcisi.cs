using System.Globalization;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Finans Asistanı'nın tüm analiz ve sohbet bileşenlerinde ortak kullanılan metin, tarih ve sayı yardımcıları.
    /// Sayı/tarih biçimlerinin sunucu sistem dilinden bağımsız olarak her zaman Türkçe (<c>tr-TR</c>) çıkmasını sağlar.
    /// </summary>
    public static class AsistanMetinYardimcisi
    {
        /// <summary>Türkçe büyük/küçük harf dönüşümü, ay adları ve sayı biçimlendirmesi için ortak kültür.</summary>
        public static readonly CultureInfo Tr = new("tr-TR");

        /// <summary>İçinde bulunulan ayın ilk gününü (<c>00:00:00</c>) döner.</summary>
        public static DateTime BuAyBasi() => new(DateTime.Today.Year, DateTime.Today.Month, 1);

        /// <summary>Tutarı Türkçe binlik/ondalık ayırıcılarıyla ve TL simgesiyle biçimlendirir (ör. <c>1.250,00 ₺</c>).</summary>
        public static string Para(decimal tutar) => $"{tutar.ToString("N2", Tr)} ₺";

        /// <summary>Oranı tek ondalık basamakla Türkçe biçimlendirir (ör. <c>42,5</c>).</summary>
        public static string Yuzde(decimal oran) => oran.ToString("N1", Tr);

        /// <summary>Tarihi <c>gg.aa.yyyy</c> biçiminde döner.</summary>
        public static string Tarih(DateTime tarih) => tarih.ToString("dd.MM.yyyy", Tr);

        /// <summary>Tarihin Türkçe ay adını döner (ör. <c>Aralık</c>).</summary>
        public static string AyAdi(DateTime tarih) => tarih.ToString("MMMM", Tr);

        /// <summary>Tarihin Türkçe ay ve yıl adını döner (ör. <c>Aralık 2026</c>).</summary>
        public static string AyYil(DateTime tarih) => tarih.ToString("MMMM yyyy", Tr);

        /// <summary>Verilen metnin anahtar kelimelerden en az birini içerip içermediğini kontrol eder.</summary>
        public static bool IcerirMi(string metin, params string[] anahtarlar)
            => anahtarlar.Any(k => metin.Contains(k, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// İlk kullanıcı sorusundan sol panelde gösterilecek kısa sohbet başlığını üretir.
        /// Satır sonları ve fazla boşluklar tek boşluğa indirilir; 42 karakterden uzunsa kısaltılıp <c>...</c> eklenir.
        /// </summary>
        public static string BaslikOlustur(string soru)
        {
            string tekSatir = string.Join(" ", soru.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            if (tekSatir.Length == 0) return "Finans Sohbeti";
            if (tekSatir.Length > 42)
                tekSatir = tekSatir.Substring(0, 42).TrimEnd() + "...";
            return char.ToUpper(tekSatir[0], Tr) + tekSatir.Substring(1);
        }

        /// <summary>
        /// İki dönem arasındaki yüzde değişimi okunabilir Türkçe metne çevirir.
        /// Eski değer sıfırken bölme hatası oluşmaması için özel durumlar ayrıca ele alınır.
        /// </summary>
        public static string YuzdeFarkMetni(decimal eski, decimal yeni)
        {
            if (eski == 0 && yeni == 0) return "Değişim yok";
            if (eski == 0) return "Yeni kayıt";
            decimal oran = ((yeni - eski) / eski) * 100;
            return oran >= 0 ? $"+%{Yuzde(oran)} artış" : $"%{Yuzde(oran)} azalış";
        }

        /// <summary>Selamlama veya yardım istendiğinde gösterilen tanıtım metni.</summary>
        public static string YardimMetni() =>
            "Merhaba! Ben yerel ve gizlilik odaklı Finans Asistanınızım. Verileriniz dışarıya çıkmadan doğrudan kendi muhasebe kayıtlarınız üzerinden analiz yaparım.\n\n" +
            "Bana şu konularda soru sorabilirsiniz:\n" +
            "• Günlük veya aylık gelir, gider ve net kâr/zarar özeti\n" +
            "• Geçen ay ile bu ayın karşılaştırmalı analizi\n" +
            "• En çok harcama yapılan gider kategorileri\n" +
            "• Yaklaşan ve vadesi geçen borç hatırlatıcıları\n" +
            "• En aktif müşteri ve tedarikçi (cari) özetleri\n" +
            "• Nakit akışınıza özel risk ve tasarruf tavsiyeleri";

        /// <summary>Hiçbir analiz kuralıyla eşleşmeyen sorular için örnek soru önerilerini içeren varsayılan yanıt.</summary>
        public static string EslesmeyenSoruMetni() =>
            "Sorunuzu tam olarak eşleştiremedim. Şu konularda anlık analiz yapabilirim:\n\n" +
            "• \"Bu ay finansal özetim nasıl?\"\n" +
            "• \"Bugün ne kadar harcama yaptım?\"\n" +
            "• \"En çok hangi kategoride harcama yaptım?\"\n" +
            "• \"Yaklaşan veya geciken borçlarım neler?\"\n" +
            "• \"Geçen aya göre gelir gider karşılaştırması yap\"\n" +
            "• \"En çok işlem yaptığım cari hesaplar hangileri?\"\n" +
            "• \"Finansal durumuma göre ne tavsiye edersin?\"";
    }
}
