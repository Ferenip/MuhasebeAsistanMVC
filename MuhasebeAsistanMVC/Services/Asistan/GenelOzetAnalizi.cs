using System.Text;
using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// İçinde bulunulan ayın gelir/gider/net durumunu, tüm zamanlar genel kasasını,
    /// ödenmemiş borç toplamını ve aylık gider/gelir oranını tek özet halinde sunan analiz bileşeni.
    /// </summary>
    public class GenelOzetAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public GenelOzetAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 70;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "özet", "ozet", "durum", "rapor", "genel", "nasıl", "nasil", "kâr", "kar", "zarar", "net");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            var ayBasi = BuAyBasi();
            var toplam = await _veriRepo.AyVeTumZamanToplaminiGetirAsync(kullaniciId, ayBasi);
            var borc = await _veriRepo.OdenmemisBorcToplaminiGetirAsync(kullaniciId);

            decimal ayNet = toplam.AyGelir - toplam.AyGider;
            decimal tumNet = toplam.TumGelir - toplam.TumGider;
            string ayAdi = AyYil(DateTime.Today);

            var sb = new StringBuilder();
            sb.AppendLine($"📊 {ayAdi} Finansal Özeti:");
            sb.AppendLine($"• Bu Ay Toplam Gelir: {Para(toplam.AyGelir)}");
            sb.AppendLine($"• Bu Ay Toplam Gider: {Para(toplam.AyGider)}");
            sb.AppendLine($"• Bu Ay Net Durum: {Para(ayNet)} ({(ayNet >= 0 ? "Kârda" : "Zararda")})");
            sb.AppendLine();
            sb.AppendLine($"💼 Genel Kasa (Tüm Zamanlar): {Para(tumNet)}");
            sb.AppendLine($"🔔 Ödenmemiş Borçlar: {borc.Adet} adet (Toplam {Para(borc.Toplam)})");

            if (toplam.AyGelir > 0)
            {
                decimal giderOrani = (toplam.AyGider / toplam.AyGelir) * 100;
                sb.AppendLine();
                sb.Append($"📌 Değerlendirme: Bu ay gelirinizin %{Yuzde(giderOrani)} kadarı giderlere gitti.");
            }

            return sb.ToString();
        }
    }
}
