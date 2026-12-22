using System.Text;
using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Bu ay ve tüm zamanlar gider toplamları ile tek seferdeki en büyük gider kaydını sunan analiz bileşeni.
    /// </summary>
    public class GiderAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public GiderAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 90;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "gider", "masraf", "harcama", "fatura");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            var ayBasi = BuAyBasi();
            var tutar = await _veriRepo.GiderToplaminiGetirAsync(kullaniciId, ayBasi);
            var enBuyuk = await _veriRepo.EnBuyukTekGideriGetirAsync(kullaniciId);

            if (tutar.TumTutar == 0)
                return "Henüz kayıtlı bir gider hareketiniz bulunmuyor.";

            var sb = new StringBuilder();
            sb.AppendLine("📉 Gider Analiziniz:");
            sb.AppendLine($"• Bu Ay Toplam Gider: {Para(tutar.AyTutar)}");
            sb.AppendLine($"• Tüm Zamanlar Toplam Gider: {Para(tutar.TumTutar)}");
            if (enBuyuk != null)
                sb.Append($"• Tek Seferdeki En Büyük Gider: {enBuyuk.Ad} ({Para(enBuyuk.Tutar)})");

            return sb.ToString();
        }
    }
}
