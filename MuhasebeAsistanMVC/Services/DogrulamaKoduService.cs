using System.Security.Cryptography;
using System.Text;
using MuhasebeAsistanMVC.Repositories;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IDogrulamaKoduService"/> uygulaması.
    /// Kodları kriptografik rastgele üretir, veritabanında yalnızca SHA-256 hash olarak saklar,
    /// zamanlama saldırısına karşı sabit zamanlı karşılaştırma (<see cref="CryptographicOperations.FixedTimeEquals"/>) yapar
    /// ve spam/brute-force korumalarını (60 sn bekleme, 5 dk geçerlilik, en fazla 5 hatalı deneme) uygular.
    /// </summary>
    public class DogrulamaKoduService : IDogrulamaKoduService
    {
        private readonly IDogrulamaKoduRepository _kodRepo;
        private readonly IEmailService _emailService;

        private const int GecerlilikDakika = 5;
        private const int BeklemeSaniye = 60;
        private const int MaxHataliDeneme = 5;

        public DogrulamaKoduService(IDogrulamaKoduRepository kodRepo, IEmailService emailService)
        {
            _kodRepo = kodRepo;
            _emailService = emailService;
        }

        /// <inheritdoc />
        public async Task<(bool Basarili, string Mesaj)> KodOlusturVeGonderAsync(int kullaniciId, string aliciEposta, string adSoyad, string amac)
        {
            // 1) 60 saniye spam / cooldown kontrolü
            DateTime? sonTarih = await _kodRepo.SonOlusturmaTarihiGetirAsync(kullaniciId, amac);
            if (sonTarih.HasValue)
            {
                double gecenSaniye = (DateTime.Now - sonTarih.Value).TotalSeconds;
                if (gecenSaniye < BeklemeSaniye)
                {
                    int kalan = (int)Math.Ceiling(BeklemeSaniye - gecenSaniye);
                    return (false, $"Yeni bir doğrulama kodu istemek için lütfen {kalan} saniye bekleyin.");
                }
            }

            // 2) Aynı amaç için önceden açılmış kullanılmamış kodları iptal et
            await _kodRepo.OncekiKodlariIptalEtAsync(kullaniciId, amac);

            // 3) Kriptografik rastgele 6 haneli kod üret ve hash'ini kaydet (DB'de düz metin tutulmaz)
            string yeniKod = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            DateTime bitisTarihi = DateTime.Now.AddMinutes(GecerlilikDakika);
            string kodHash = KodHashle(kullaniciId, amac, yeniKod);

            await _kodRepo.EkleAsync(kullaniciId, kodHash, amac, bitisTarihi);

            // 4) E-postayı gönder; HTML enjeksiyonuna karşı ad-soyad encode edilir
            string baslik = amac == "SifreKurtarma" ? "Şifre Kurtarma Doğrulama Kodu" : "Şifre Değiştirme Doğrulama Kodu";
            string html = $@"
                <div style='font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:auto;padding:24px;border:1px solid #d1e7dd;border-radius:10px;'>
                    <h2 style='color:#14532D;margin-top:0;'>MuhasebeAsistan Güvenlik Kodu</h2>
                    <p>Merhaba <strong>{System.Net.WebUtility.HtmlEncode(adSoyad)}</strong>,</p>
                    <p>Talebiniz doğrultusunda oluşturulan tek kullanımlık doğrulama kodunuz:</p>
                    <div style='font-size:32px;font-weight:bold;letter-spacing:8px;color:#14532D;background:#ecfdf5;padding:16px;text-align:center;border-radius:8px;margin:18px 0;'>
                        {yeniKod}
                    </div>
                    <p style='color:#555;font-size:13px;'>Bu kod <strong>{GecerlilikDakika} dakika</strong> boyunca geçerlidir. Bu işlemi siz başlatmadıysanız bu e-postayı dikkate almayın.</p>
                </div>";

            var mailSonuc = await _emailService.MailGonderAsync(aliciEposta, baslik, html);
            if (!mailSonuc.Basarili)
            {
                // Mail gitmediyse kayıt bırakılmaz; kullanıcı 60 sn cooldown'a takılmadan hemen tekrar deneyebilsin
                await _kodRepo.SilAsync(kullaniciId, amac, kodHash);
                return (false, mailSonuc.Mesaj);
            }

            return (true, $"Doğrulama kodu kayıtlı e-posta adresinize gönderildi. Kod {GecerlilikDakika} dakika geçerlidir.");
        }

        /// <inheritdoc />
        public async Task<(bool Gecerli, string Mesaj)> KoduDogrulaVeTuketAsync(int kullaniciId, string girilenKod, string amac)
        {
            var aktifKod = await _kodRepo.SonAktifKoduBulAsync(kullaniciId, amac);
            if (aktifKod == null)
                return (false, "Aktif bir doğrulama kodu bulunamadı. Lütfen yeni kod isteyin.");

            // Süresi dolmuş kodu tüketerek bir sonraki denemede tekrar okunmasını engelle
            if (DateTime.Now > aktifKod.BitisTarihi)
            {
                await _kodRepo.KoduTuketAsync(aktifKod.KodId);
                return (false, "Doğrulama kodunun süresi dolmuş. Lütfen yeni kod isteyin.");
            }

            // Hatalı deneme limitine ulaşıldıysa kodu iptal et
            if (aktifKod.HataliDenemeSayisi >= MaxHataliDeneme)
            {
                await _kodRepo.KoduTuketAsync(aktifKod.KodId);
                return (false, "Çok fazla hatalı deneme yaptınız. Kod iptal edildi, yeni kod isteyin.");
            }

            // Zamanlama (timing) saldırısına karşı hash'ler sabit sürede karşılaştırılır
            string girilenHash = KodHashle(kullaniciId, amac, girilenKod?.Trim() ?? string.Empty);
            bool kodEslesti = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(aktifKod.KodHash.Trim()),
                Encoding.UTF8.GetBytes(girilenHash));

            if (!kodEslesti)
            {
                await _kodRepo.HataliDenemeArtirAsync(aktifKod.KodId);

                int kalanHak = MaxHataliDeneme - (aktifKod.HataliDenemeSayisi + 1);
                return (false, kalanHak > 0
                    ? $"Doğrulama kodu hatalı. Kalan deneme hakkınız: {kalanHak}"
                    : "Hatalı deneme limitine ulaşıldı. Lütfen yeni kod isteyin.");
            }

            // Kod doğru -> tek kullanımlık olduğu için hemen tüketilir
            await _kodRepo.KoduTuketAsync(aktifKod.KodId);
            return (true, "Doğrulama kodu onaylandı.");
        }

        /// <summary>
        /// Kodu kullanıcı kimliğine ve amaca bağlayarak SHA-256 ile hashler;
        /// böylece aynı 6 haneli sayı farklı bir kullanıcı ya da amaç için geçerli olmaz.
        /// </summary>
        private static string KodHashle(int kullaniciId, string amac, string kod)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{kullaniciId}|{amac}|{kod}"));
            return Convert.ToHexString(bytes);
        }
    }
}
