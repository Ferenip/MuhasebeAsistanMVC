using System.Net;
using MuhasebeAsistanMVC.Repositories;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IBildirimService"/> uygulaması.
    /// Mail gönderilecek kayıtları <see cref="IHatirlaticiRepository"/> üzerinden alır,
    /// HTML gövdesini oluşturur ve gönderimi <see cref="IEmailService"/> üzerinden gerçekleştirir.
    /// </summary>
    public class BildirimService : IBildirimService
    {
        private readonly IHatirlaticiRepository _hatirlaticiRepository;
        private readonly IEmailService _emailService;

        public BildirimService(IHatirlaticiRepository hatirlaticiRepository, IEmailService emailService)
        {
            _hatirlaticiRepository = hatirlaticiRepository;
            _emailService = emailService;
        }

        /// <inheritdoc />
        public async Task<(int GonderilenSayisi, string? HataMesaji)> YaklasanBorcMailleriniGonderAsync(int kullaniciId)
        {
            var gonderilecekler = await _hatirlaticiRepository.MailGonderilecekleriGetirAsync(kullaniciId);
            if (gonderilecekler.Count == 0)
                return (0, null);

            int gonderilen = 0;
            string? sonHata = null;

            foreach (var kayit in gonderilecekler)
            {
                string konu = $"Ödeme Hatırlatması: {kayit.Baslik} ({kayit.SonOdemeTarihi:dd.MM.yyyy})";
                string html = HatirlatmaMailHtmlOlustur(kayit);

                var sonuc = await _emailService.MailGonderAsync(kayit.Eposta, konu, html);

                if (sonuc.Basarili)
                {
                    // Aynı borç için sayfa her yenilendiğinde tekrar mail gitmemesi için işaretlenir.
                    await _hatirlaticiRepository.MailGonderildiIsaretleAsync(kayit.HatirlaticiId, kullaniciId);
                    gonderilen++;
                }
                else
                {
                    sonHata = sonuc.Mesaj;
                    // SMTP ayarı eksik veya erişilemezse kalan kayıtlar için boş yere tekrar timeout bekleme.
                    break;
                }
            }

            return (gonderilen, sonHata);
        }

        /// <summary>
        /// Hatırlatma e-postasının HTML şablonunu üretir. Kullanıcıdan gelen tüm metinler HTML-encode edilir.
        /// </summary>
        private static string HatirlatmaMailHtmlOlustur(MailBekleyenHatirlatici kayit)
        {
            int kalanGun = (kayit.SonOdemeTarihi.Date - DateTime.Today).Days;
            string durumMetni = kalanGun < 0
                ? $"Vadesi {Math.Abs(kalanGun)} gün geçmiştir."
                : (kalanGun == 0 ? "Son ödeme günü BUGÜNDÜR." : $"Son ödeme tarihine {kalanGun} gün kalmıştır.");

            return $@"
                    <div style='font-family:Segoe UI,Arial,sans-serif;max-width:540px;margin:auto;padding:24px;border:1px solid #d1e7dd;border-radius:10px;'>
                        <h2 style='color:#14532D;margin-top:0;'>🔔 Ödeme Hatırlatma Bildirimi</h2>
                        <p>Merhaba <strong>{WebUtility.HtmlEncode(kayit.AdSoyad)}</strong>,</p>
                        <p>Yaklaşan ödeme kaydınız için hatırlatma bildirimi:</p>
                        <table style='width:100%;border-collapse:collapse;margin:14px 0;font-size:14px;'>
                            <tr><td style='padding:8px;border:1px solid #e5e7eb;background:#f9fafb;font-weight:bold;'>Ödeme Başlığı</td><td style='padding:8px;border:1px solid #e5e7eb;'>{WebUtility.HtmlEncode(kayit.Baslik)}</td></tr>
                            <tr><td style='padding:8px;border:1px solid #e5e7eb;background:#f9fafb;font-weight:bold;'>Cari Hesap</td><td style='padding:8px;border:1px solid #e5e7eb;'>{WebUtility.HtmlEncode(kayit.CariAdi)}</td></tr>
                            <tr><td style='padding:8px;border:1px solid #e5e7eb;background:#f9fafb;font-weight:bold;'>Ödenecek Tutar</td><td style='padding:8px;border:1px solid #e5e7eb;font-weight:bold;color:#b91c1c;'>{kayit.Tutar:N2} ₺</td></tr>
                            <tr><td style='padding:8px;border:1px solid #e5e7eb;background:#f9fafb;font-weight:bold;'>Son Ödeme Tarihi</td><td style='padding:8px;border:1px solid #e5e7eb;'>{kayit.SonOdemeTarihi:dd.MM.yyyy}</td></tr>
                        </table>
                        <p style='color:#b45309;font-weight:bold;'>{durumMetni}</p>
                        <p style='color:#6b7280;font-size:12px;'>Ödemeyi tamamladığınızda MuhasebeAsistan panelinizden 'Ödendi İşaretle' butonuna basabilirsiniz.</p>
                    </div>";
        }
    }
}
