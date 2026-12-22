using System.Text;
using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Geçen ay ile içinde bulunulan ayın gelir, gider ve net kâr değerlerini
    /// yüzdesel değişimle birlikte karşılaştıran analiz bileşeni.
    /// </summary>
    public class AyKarsilastirmaAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public AyKarsilastirmaAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 20;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "geçen ay", "gecen ay", "karşılaştır", "karsilastir", "fark", "artış", "artis", "düşüş", "dusus");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            var buAyBas = BuAyBasi();
            var gecenAyBas = buAyBas.AddMonths(-1);

            var toplam = await _veriRepo.AyKarsilastirmaToplaminiGetirAsync(kullaniciId, buAyBas, gecenAyBas);

            string gelirDegisim = YuzdeFarkMetni(toplam.GecenGelir, toplam.BuGelir);
            string giderDegisim = YuzdeFarkMetni(toplam.GecenGider, toplam.BuGider);

            var sb = new StringBuilder();
            sb.AppendLine($"📈 Aylık Karşılaştırma ({AyAdi(gecenAyBas)} vs {AyAdi(buAyBas)}):");
            sb.AppendLine($"• Gelir: {Para(toplam.GecenGelir)} → {Para(toplam.BuGelir)} ({gelirDegisim})");
            sb.AppendLine($"• Gider: {Para(toplam.GecenGider)} → {Para(toplam.BuGider)} ({giderDegisim})");
            sb.AppendLine($"• Net Kâr: {Para(toplam.GecenGelir - toplam.GecenGider)} → {Para(toplam.BuGelir - toplam.BuGider)}");

            return sb.ToString();
        }
    }
}
