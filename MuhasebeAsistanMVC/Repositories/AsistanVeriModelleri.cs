namespace MuhasebeAsistanMVC.Repositories
{
    // Bu dosya, Finans Asistanı analizlerinin veritabanından çektiği ham veri parçalarını (salt okunur kayıtlar) toplar.
    // Analiz sınıfları bu kayıtları alıp yalnızca metne dönüştürür; SQL ile hiçbir ilgileri yoktur.

    /// <summary>Bugünün gelir/gider toplamı ve işlem adetleri.</summary>
    public sealed record BugunOzeti(decimal Gelir, decimal Gider, int GelirAdet, int GiderAdet);

    /// <summary>Belirli bir ay başından itibaren ve tüm zamanlar için gelir/gider toplamları.</summary>
    public sealed record AyVeTumZamanToplami(decimal AyGelir, decimal AyGider, decimal TumGelir, decimal TumGider);

    /// <summary>Bu ay ve geçen ay için gelir/gider toplamları (karşılaştırma analizi için).</summary>
    public sealed record AyKarsilastirmaToplami(decimal BuGelir, decimal BuGider, decimal GecenGelir, decimal GecenGider);

    /// <summary>Yalnızca bir ayın gelir ve gider toplamı.</summary>
    public sealed record AylikGelirGider(decimal Gelir, decimal Gider);

    /// <summary>Tek bir işlem türü (gelir veya gider) için "bu ay" ve "tüm zamanlar" toplamı.</summary>
    public sealed record AyVeTumZamanTutari(decimal AyTutar, decimal TumTutar);

    /// <summary>Bir grup borç hatırlatıcısının adedi ve toplam tutarı.</summary>
    public sealed record BorcToplami(int Adet, decimal Toplam);

    /// <summary>Bir kategorinin toplam tutarı ve işlem adedi (adet gerekmeyen sorgularda 0 gelir).</summary>
    public sealed record KategoriTutari(string Ad, decimal Tutar, int Adet = 0);

    /// <summary>Ödenmemiş bir borç hatırlatıcısı.</summary>
    public sealed record OdenmemisBorc(string Baslik, decimal Tutar, DateTime Vade, int BildirGun);

    /// <summary>Bir cari hesabın işlem adedi ve toplam işlem hacmi.</summary>
    public sealed record CariHacmi(string Ad, string Tur, int Adet, decimal Hacim);
}
