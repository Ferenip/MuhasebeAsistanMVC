using System.Text;
using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Bugüne ait gelir, gider ve günlük net nakit özetini üreten analiz bileşeni.
    /// En yüksek önceliğe sahiptir; örneğin "Bugün ne kadar harcama yaptım?" sorusu
    /// genel gider analizi yerine gün içi özete yönlendirilir.
    /// </summary>
    public class BugunAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public BugunAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 10;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "bugün", "bugun");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            var ozet = await _veriRepo.BugunOzetiGetirAsync(kullaniciId);

            if (ozet.GelirAdet == 0 && ozet.GiderAdet == 0)
                return $"📅 Bugün ({Tarih(DateTime.Today)}) için kayıtlı herhangi bir gelir veya gider işleminiz bulunmuyor.";

            var sb = new StringBuilder();
            sb.AppendLine($"📅 Bugünün Özeti ({Tarih(DateTime.Today)}):");
            sb.AppendLine($"• Gelir: {Para(ozet.Gelir)} ({ozet.GelirAdet} işlem)");
            sb.AppendLine($"• Gider / Harcama: {Para(ozet.Gider)} ({ozet.GiderAdet} işlem)");
            sb.Append($"• Günlük Net: {Para(ozet.Gelir - ozet.Gider)}");
            return sb.ToString();
        }
    }
}
