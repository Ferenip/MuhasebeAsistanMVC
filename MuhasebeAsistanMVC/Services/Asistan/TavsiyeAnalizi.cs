using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Kullanıcının geciken borçlarını, bu ayki nakit dengesini ve tek bir gider kategorisinde
    /// yoğunlaşma (%40 ve üzeri) olup olmadığını değerlendirip kişiselleştirilmiş öneriler üreten analiz bileşeni.
    /// </summary>
    public class TavsiyeAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public TavsiyeAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 60;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "tavsiye", "öneri", "oneri", "risk", "tasarruf", "ne yapmalı", "ne yapmali");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            var ayBasi = BuAyBasi();

            var aylik = await _veriRepo.AylikGelirGiderGetirAsync(kullaniciId, ayBasi);
            var geciken = await _veriRepo.GecikenBorcToplaminiGetirAsync(kullaniciId);

            string? baskinKat = null;
            decimal baskinOran = 0;

            // Bu ay hiç gider yoksa kategori yoğunlaşması sorgusunu boşuna çalıştırmayız.
            if (aylik.Gider > 0)
            {
                var baskin = await _veriRepo.AyinBaskinGiderKategorisiniGetirAsync(kullaniciId, ayBasi);
                if (baskin != null)
                {
                    baskinKat = baskin.Ad;
                    baskinOran = (baskin.Tutar / aylik.Gider) * 100;
                }
            }

            var oneriler = new List<string>();

            // 1) Gecikmiş ödeme uyarısı (en acil nakit riski)
            if (geciken.Adet > 0)
                oneriler.Add($"⚠️ Öncelikli Risk: Vadesi geçmiş {geciken.Adet} adet ödemeniz ({Para(geciken.Toplam)}) bulunuyor. Gecikme faizi oluşmaması için ilk olarak bunları kapatın.");

            // 2) Bu ayın nakit dengesi değerlendirmesi
            if (aylik.Gider > aylik.Gelir && (aylik.Gelir > 0 || aylik.Gider > 0))
                oneriler.Add($"📉 Nakit Dengesi: Bu ay giderleriniz gelirlerinizden {Para(aylik.Gider - aylik.Gelir)} fazla. Zorunlu olmayan harcamaları ertelemeniz nakit akışını rahatlatır.");
            else if (aylik.Gelir > aylik.Gider)
                oneriler.Add($"✅ Sağlıklı Nakit Akışı: Bu ay {Para(aylik.Gelir - aylik.Gider)} net artıdasınız. Bu tutarın en az %20'sini acil durum rezervi olarak ayırabilirsiniz.");

            // 3) Tek kategoride %40 ve üzeri gider yoğunlaşması kontrolü
            if (baskinKat != null && baskinOran >= 40)
                oneriler.Add($"🔍 Maliyet Yoğunlaşması: Bu ayki giderlerinizin %{Yuzde(baskinOran)} kadarı tek başına '{baskinKat}' kategorisinden oluşuyor. Bu kalemde tedarikçi veya sözleşme revizyonu yapmanız kârlılığı doğrudan artırır.");

            if (oneriler.Count == 0)
                oneriler.Add("ℹ️ Size özel öneri üretebilmem için bu aya ait birkaç gelir/gider kaydı ve ödeme hatırlatıcısı eklemeniz yeterlidir.");

            return "💡 Size Özel Finansal Tavsiyeler:\n\n" + string.Join("\n\n", oneriler);
        }
    }
}
