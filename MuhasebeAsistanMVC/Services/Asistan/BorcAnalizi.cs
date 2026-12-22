using System.Text;
using MuhasebeAsistanMVC.Repositories;
using static MuhasebeAsistanMVC.Services.Asistan.AsistanMetinYardimcisi;

namespace MuhasebeAsistanMVC.Services.Asistan
{
    /// <summary>
    /// Ödenmemiş borç hatırlatıcılarını vadesi geçenler ve yaklaşanlar olarak gruplayıp özetleyen analiz bileşeni.
    /// </summary>
    public class BorcAnalizi : IAsistanAnalizi
    {
        private readonly IAsistanVeriRepository _veriRepo;

        public BorcAnalizi(IAsistanVeriRepository veriRepo)
        {
            _veriRepo = veriRepo;
        }

        /// <inheritdoc />
        public int Oncelik => 30;

        /// <inheritdoc />
        public bool EslesirMi(string kucukHarfSoru)
            => IcerirMi(kucukHarfSoru, "borç", "borc", "ödeme", "odeme", "vade", "yaklaşan", "yaklasan", "geciken", "hatırlat", "hatirlat");

        /// <inheritdoc />
        public async Task<string> AnalizEtAsync(int kullaniciId)
        {
            var borclar = await _veriRepo.OdenmemisBorclariGetirAsync(kullaniciId);

            if (borclar.Count == 0)
                return "🎉 Harika haber! Şu an ödenmemiş herhangi bir borç hatırlatıcınız bulunmuyor.";

            var bugun = DateTime.Today;
            decimal toplam = borclar.Sum(x => x.Tutar);

            // Gecikenler: vade tarihi bugünden önce. Yaklaşanlar: kullanıcının belirlediği bildirim penceresine girenler.
            var gecikenler = borclar.Where(x => x.Vade.Date < bugun).ToList();
            var yaklasanlar = borclar.Where(x => x.Vade.Date >= bugun && (x.Vade.Date - bugun).Days <= x.BildirGun).ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"🔔 Ödenmemiş Borç Özeti ({borclar.Count} kayıt • Toplam {Para(toplam)}):");

            if (gecikenler.Any())
            {
                sb.AppendLine();
                sb.AppendLine($"⚠️ Vadesi Geçenler ({gecikenler.Count} adet):");
                foreach (var b in gecikenler.Take(5))
                    sb.AppendLine($"• {b.Baslik}: {Para(b.Tutar)} (Son tarih: {Tarih(b.Vade)})");
            }

            if (yaklasanlar.Any())
            {
                sb.AppendLine();
                sb.AppendLine($"⏳ Vadesi Yaklaşanlar ({yaklasanlar.Count} adet):");
                foreach (var b in yaklasanlar.Take(5))
                {
                    int gun = (b.Vade.Date - bugun).Days;
                    sb.AppendLine($"• {b.Baslik}: {Para(b.Tutar)} ({(gun == 0 ? "Bugün son gün" : $"{gun} gün kaldı")})");
                }
            }

            // Ne geciken ne de bildirim eşiğine giren borç yoksa, yine de en yakın vadedeki kayıt gösterilir.
            if (!gecikenler.Any() && !yaklasanlar.Any())
            {
                var ilk = borclar.First();
                sb.AppendLine($"• En yakın ödemeniz: {ilk.Baslik} — {Para(ilk.Tutar)} ({Tarih(ilk.Vade)})");
            }

            return sb.ToString();
        }
    }
}
