using ClosedXML.Excel;
using MuhasebeAsistanMVC.Repositories;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IExcelRaporService"/> uygulaması.
    /// Verileri <see cref="IRaporRepository"/> üzerinden alıp ClosedXML ile bellek içinde (diske yazmadan)
    /// makrosuz <c>.xlsx</c> raporu üretir. Kullanıcı kaynaklı metinleri Excel Formula Injection saldırılarına
    /// karşı temizler.
    /// </summary>
    public class ExcelRaporService : IExcelRaporService
    {
        private const string TutarBicimi = "#,##0.00 ₺";
        private const string TarihBicimi = "dd.MM.yyyy";
        private static readonly XLColor BaslikArkaPlan = XLColor.FromHtml("#14532D");
        private static readonly XLColor NetKarArkaPlan = XLColor.FromHtml("#ECFDF5");

        private readonly IRaporRepository _raporRepository;

        public ExcelRaporService(IRaporRepository raporRepository)
        {
            _raporRepository = raporRepository;
        }

        /// <summary>
        /// Excel Formula / CSV Injection koruması:
        /// <c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>, sekme veya satır başı karakteriyle başlayan metinlerin başına
        /// tek tırnak (<c>'</c>) koyarak Excel'in bunları formül olarak çalıştırmasını engeller.
        /// </summary>
        private static string GuvenliMetin(string? metin)
        {
            if (string.IsNullOrEmpty(metin))
                return string.Empty;

            char ilk = metin[0];
            if (ilk == '=' || ilk == '+' || ilk == '-' || ilk == '@' || ilk == '\t' || ilk == '\r')
            {
                return "'" + metin;
            }
            return metin;
        }

        /// <inheritdoc />
        public async Task<byte[]> KullaniciFinansRaporuOlusturAsync(int kullaniciId, string isletmeAdi)
        {
            // 1) Verileri yalnızca oturum kullanıcısı için çek ve özet toplamları hesapla.
            var islemler = await _raporRepository.IslemleriGetirAsync(kullaniciId);
            var borclar = await _raporRepository.BorclariGetirAsync(kullaniciId);

            decimal toplamGelir = 0;
            decimal toplamGider = 0;
            foreach (var item in islemler)
            {
                if (item.Tur == IslemTurleri.Gelir)
                    toplamGelir += item.Tutar;
                else
                    toplamGider += item.Tutar;
            }

            decimal bekleyenBorc = 0;
            foreach (var borc in borclar)
            {
                if (!borc.OdendiMi)
                    bekleyenBorc += borc.Tutar;
            }

            // 2) Çalışma kitabını 3 sekme halinde RAM'de oluştur.
            using var workbook = new XLWorkbook();

            OzetSekmesiniOlustur(workbook, isletmeAdi, toplamGelir, toplamGider, bekleyenBorc);
            MaliHareketlerSekmesiniOlustur(workbook, islemler);
            OdemeHatirlaticilariSekmesiniOlustur(workbook, borclar);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        /// <summary>Sekme 1: İşletme başlığı ve temel mali özet tablosu.</summary>
        private static void OzetSekmesiniOlustur(
            XLWorkbook workbook,
            string isletmeAdi,
            decimal toplamGelir,
            decimal toplamGider,
            decimal bekleyenBorc)
        {
            var wsOzet = workbook.Worksheets.Add("Finansal Özet");
            wsOzet.Cell("A1").Value = GuvenliMetin($"{isletmeAdi} - Mali Özet Raporu");
            wsOzet.Range("A1:B1").Merge().Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(BaslikArkaPlan);
            wsOzet.Cell("A2").Value = "Rapor Tarihi:";
            wsOzet.Cell("B2").Value = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

            wsOzet.Cell("A4").Value = "Kalem";
            wsOzet.Cell("B4").Value = "Tutar (TL)";
            BaslikSatiriniBicimlendir(wsOzet.Range("A4:B4"));

            wsOzet.Cell("A5").Value = "Toplam Gelir";
            wsOzet.Cell("B5").Value = toplamGelir;
            wsOzet.Cell("A6").Value = "Toplam Gider";
            wsOzet.Cell("B6").Value = toplamGider;
            wsOzet.Cell("A7").Value = "Net Kâr / Zarar";
            wsOzet.Cell("B7").Value = toplamGelir - toplamGider;
            wsOzet.Cell("A8").Value = "Ödenmemiş Yaklaşan Borçlar";
            wsOzet.Cell("B8").Value = bekleyenBorc;

            wsOzet.Range("B5:B8").Style.NumberFormat.Format = TutarBicimi;
            wsOzet.Range("A7:B7").Style.Font.SetBold().Fill.SetBackgroundColor(NetKarArkaPlan);
            wsOzet.Range("A4:B8").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            wsOzet.Range("A4:B8").Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            wsOzet.Columns().AdjustToContents();
        }

        /// <summary>Sekme 2: Tüm gelir ve gider hareketlerinin ayrıntılı listesi.</summary>
        private static void MaliHareketlerSekmesiniOlustur(XLWorkbook workbook, List<RaporIslemSatiri> islemler)
        {
            var wsIslem = workbook.Worksheets.Add("Mali Hareketler");
            string[] basliklar = { "Tarih", "Tür", "Kategori", "Cari Hesap", "Tutar (TL)", "Fatura No", "Açıklama" };
            for (int i = 0; i < basliklar.Length; i++)
                wsIslem.Cell(1, i + 1).Value = basliklar[i];

            BaslikSatiriniBicimlendir(wsIslem.Range(1, 1, 1, basliklar.Length));

            int satir = 2;
            foreach (var item in islemler)
            {
                wsIslem.Cell(satir, 1).Value = item.Tarih;
                wsIslem.Cell(satir, 1).Style.DateFormat.Format = TarihBicimi;
                wsIslem.Cell(satir, 2).Value = GuvenliMetin(item.Tur);
                wsIslem.Cell(satir, 3).Value = GuvenliMetin(item.Kategori);
                wsIslem.Cell(satir, 4).Value = GuvenliMetin(item.Cari);
                wsIslem.Cell(satir, 5).Value = item.Tutar;
                wsIslem.Cell(satir, 5).Style.NumberFormat.Format = TutarBicimi;
                wsIslem.Cell(satir, 6).Value = GuvenliMetin(item.FaturaNo);
                wsIslem.Cell(satir, 7).Value = GuvenliMetin(item.Aciklama);
                satir++;
            }

            wsIslem.Columns().AdjustToContents();
        }

        /// <summary>Sekme 3: Ödenmiş ve bekleyen tüm borç hatırlatıcıları.</summary>
        private static void OdemeHatirlaticilariSekmesiniOlustur(XLWorkbook workbook, List<RaporBorcSatiri> borclar)
        {
            var wsBorc = workbook.Worksheets.Add("Ödeme Hatırlatıcıları");
            string[] basliklar = { "Borç Başlığı", "Cari Hesap", "Tutar (TL)", "Son Ödeme Tarihi", "Durum", "Açıklama" };
            for (int i = 0; i < basliklar.Length; i++)
                wsBorc.Cell(1, i + 1).Value = basliklar[i];

            BaslikSatiriniBicimlendir(wsBorc.Range(1, 1, 1, basliklar.Length));

            int satir = 2;
            foreach (var borc in borclar)
            {
                wsBorc.Cell(satir, 1).Value = GuvenliMetin(borc.Baslik);
                wsBorc.Cell(satir, 2).Value = GuvenliMetin(borc.Cari);
                wsBorc.Cell(satir, 3).Value = borc.Tutar;
                wsBorc.Cell(satir, 3).Style.NumberFormat.Format = TutarBicimi;
                wsBorc.Cell(satir, 4).Value = borc.Vade;
                wsBorc.Cell(satir, 4).Style.DateFormat.Format = TarihBicimi;
                wsBorc.Cell(satir, 5).Value = borc.OdendiMi ? "Ödendi" : "Bekliyor";
                wsBorc.Cell(satir, 6).Value = GuvenliMetin(borc.Aciklama);
                satir++;
            }

            wsBorc.Columns().AdjustToContents();
        }

        /// <summary>Tablo başlık satırlarına ortak koyu yeşil tema biçimini uygular.</summary>
        private static void BaslikSatiriniBicimlendir(IXLRange aralik)
        {
            aralik.Style
                .Font.SetBold()
                .Fill.SetBackgroundColor(BaslikArkaPlan)
                .Font.SetFontColor(XLColor.White);
        }
    }
}
