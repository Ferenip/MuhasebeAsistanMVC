using System.Text;
using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Bu ay ve tüm zamanlar gelir toplamları ile en büyük gelir kaynağını (kategorisini) sunan analiz bileşeni.
    /// </summary>
    public class GelirAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public GelirAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 80;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "gelir", "satış", "satis", "tahsilat", "kazanç", "kazanc");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            var ayBasi = BuAyBasi();
            var tutar = await _veriRepo.GelirToplaminiGetirAsync(kullaniciId, ayBasi);
            var topKat = await _veriRepo.EnBuyukGelirKategorisiniGetirAsync(kullaniciId);

            if (tutar.TumTutar == 0)
                return "Henüz kayıtlı bir gelir hareketiniz bulunmuyor.";

            var sb = new StringBuilder();
            sb.AppendLine("💰 Gelir Analiziniz:");
            sb.AppendLine($"• Bu Ay Toplam Gelir: {Para(tutar.AyTutar)}");
            sb.AppendLine($"• Tüm Zamanlar Toplam Gelir: {Para(tutar.TumTutar)}");
            if (topKat != null)
                sb.Append($"• En Büyük Gelir Kaynağı: {topKat.Ad} ({Para(topKat.Tutar)})");

            return sb.ToString();
        }
    }
}
