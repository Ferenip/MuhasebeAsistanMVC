namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// <see cref="IAsistanCevapMotoru"/> uygulaması: kural tabanlı niyet yönlendirici.
    /// DI konteynerinden gelen tüm <see cref="IAsistanAnalizi"/> bileşenlerini <see cref="IAsistanAnalizi.Oncelik"/>
    /// sırasına göre tarar; ilk eşleşen analizi çalıştırır. Hiçbiri eşleşmezse selamlama/yardım kontrolü yapar,
    /// o da tutmazsa örnek soru önerilerini döner.
    /// </summary>
    public class AsistanCevapMotoru : IAsistanCevapMotoru
    {
        private readonly IReadOnlyList<IAsistanAnalizi> _analizler;

        public AsistanCevapMotoru(IEnumerable<IAsistanAnalizi> analizler)
        {
            // Öncelik sırası DI kayıt sırasından bağımsız olarak garanti altına alınır:
            // Bugün -> AyKarşılaştırma -> Borç -> Kategori -> Cari -> Tavsiye -> GenelÖzet -> Gelir -> Gider.
            _analizler = analizler.OrderBy(a => a.Oncelik).ToList();
        }

        /// <inheritdoc />
        public async Task<string> CevapUretAsync(int kullaniciId, string soru)
        {
            // Türkçe İ/ı dönüşümü bozulmasın diye tr-TR kültürüyle küçültülür.
            string kucukHarfSoru = soru.ToLower(AsistanMetinYardimcisi.Tr);

            foreach (var analiz in _analizler)
            {
                if (analiz.EslesirMi(kucukHarfSoru))
                    return await analiz.AnalizEtAsync(kullaniciId);
            }

            if (AsistanMetinYardimcisi.IcerirMi(kucukHarfSoru, "merhaba", "selam", "yardım", "yardim", "neler yapabilirsin"))
                return AsistanMetinYardimcisi.YardimMetni();

            return AsistanMetinYardimcisi.EslesmeyenSoruMetni();
        }
    }
}
