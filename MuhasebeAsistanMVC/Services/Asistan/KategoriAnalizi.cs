using System.Text;
using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Tüm zamanlarda en çok harcama yapılan ilk 5 gider kategorisini,
    /// toplam gider içindeki yüzdesel payları ve işlem adetleriyle birlikte listeleyen analiz bileşeni.
    /// </summary>
    public class KategoriAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public KategoriAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 40;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "kategori", "en çok", "en cok", "nereye", "dağılım", "dagilim");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            decimal genelGider = await _veriRepo.TumZamanGiderToplaminiGetirAsync(kullaniciId);
            var satirlar = await _veriRepo.EnCokHarcananKategorileriGetirAsync(kullaniciId);

            if (satirlar.Count == 0)
                return "Henüz kayıtlı bir gider işleminiz bulunmuyor. Mali Hareketler menüsünden gider eklediğinizde kategori dağılımınızı analiz edebilirim.";

            var sb = new StringBuilder();
            sb.AppendLine("🏷️ En Çok Harcama Yaptığınız Kategoriler (Tüm Zamanlar):");
            int sira = 1;
            foreach (var item in satirlar)
            {
                decimal pay = genelGider > 0 ? (item.Tutar / genelGider) * 100 : 0;
                sb.AppendLine($"{sira}. {item.Ad}: {Para(item.Tutar)} (%{Yuzde(pay)} • {item.Adet} işlem)");
                sira++;
            }

            return sb.ToString();
        }
    }
}
