using System.Text;
using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// İşlem hacmine göre en aktif ilk 5 müşteri/tedarikçi cari hesabını listeleyen analiz bileşeni.
    /// </summary>
    public class CariAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public CariAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 50;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "cari", "müşteri", "musteri", "tedarikçi", "tedarikci", "firma");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            var cariler = await _veriRepo.EnYuksekHacimliCarileriGetirAsync(kullaniciId);

            if (cariler.Count == 0)
                return "Henüz kayıtlı cari hesabınız bulunmuyor. Cari Hesaplar menüsünden müşteri ve tedarikçi ekleyebilirsiniz.";

            var sb = new StringBuilder();
            sb.AppendLine("🏢 En Yüksek İşlem Hacmine Sahip Cari Hesaplarınız:");
            int sira = 1;
            foreach (var c in cariler)
            {
                // Veritabanında "Musteri"/"Tedarikci" saklanır; kullanıcıya Türkçe karşılığı gösterilir.
                string turAdi = c.Tur == "Musteri" ? "Müşteri" : "Tedarikçi";
                sb.AppendLine($"{sira}. {c.Ad} ({turAdi}): {Para(c.Hacim)} ({c.Adet} işlem)");
                sira++;
            }

            return sb.ToString();
        }
    }
}
