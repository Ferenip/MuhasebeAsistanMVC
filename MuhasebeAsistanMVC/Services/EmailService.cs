using System.Net;
using System.Net.Mail;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// <see cref="IEmailService"/>'in SMTP uygulaması.
    /// Ayarları <c>SmtpSettings</c> bölümünden okur; canlı ortamda teknik hata ayrıntısını gizleyip yalnızca loga yazar.
    /// </summary>
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _env;
        private readonly ILogger<EmailService> _logger;

        private const string GenelHataMesaji = "E-posta şu anda gönderilemedi. Lütfen daha sonra tekrar deneyin.";

        public EmailService(IConfiguration configuration, IHostEnvironment env, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _env = env;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<(bool Basarili, string Mesaj)> MailGonderAsync(string aliciEposta, string konu, string htmlIcerik)
        {
            var smtp = _configuration.GetSection("SmtpSettings");
            string? host = smtp["Host"]?.Trim();
            int port = int.TryParse(smtp["Port"], out int p) ? p : 587;
            bool enableSsl = bool.TryParse(smtp["EnableSsl"], out bool ssl) && ssl;
            string? senderName = smtp["SenderName"];
            string? senderEmail = smtp["SenderEmail"]?.Trim();
            // Gmail uygulama şifresi kullanıcı tarafından 4'lü bloklar halinde boşluklu kopyalanmış olabilir
            string? appPassword = smtp["AppPassword"]?.Replace(" ", string.Empty);

            // Örnek yer tutucu değerler bırakıldıysa SMTP çağrısına hiç çıkmadan erken uyarı dön
            if (string.IsNullOrWhiteSpace(host)
                || string.IsNullOrWhiteSpace(senderEmail) || senderEmail.Contains("SENIN_GMAIL")
                || string.IsNullOrWhiteSpace(appPassword) || appPassword.Contains("GMAIL_UYGULAMA"))
            {
                _logger.LogWarning("SMTP ayarları yapılandırılmamış (SmtpSettings: Host/SenderEmail/AppPassword).");
                return (false, _env.IsDevelopment()
                    ? "SMTP e-posta ayarları henüz yapılandırılmamış (appsettings.json / User Secrets)."
                    : GenelHataMesaji);
            }

            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(senderEmail, senderName ?? "MuhasebeAsistan"),
                    Subject = konu,
                    Body = htmlIcerik,
                    IsBodyHtml = true
                };
                message.To.Add(aliciEposta);

                // UseDefaultCredentials = false ayarı Credentials atamasından önce verilmelidir; aksi halde sistem kimliği gönderilir
                using var client = new SmtpClient(host, port)
                {
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(senderEmail, appPassword),
                    EnableSsl = enableSsl
                };

                await client.SendMailAsync(message);
                return (true, "E-posta başarıyla gönderildi.");
            }
            catch (Exception ex)
            {
                // Teknik istisna ayrıntısı her ortamda loga yazılır
                _logger.LogError(ex, "E-posta gönderimi başarısız oldu.");

                // Ayrıntıyı (InnerException dahil) yalnızca geliştirme ortamında kullanıcıya göster; canlıda sızdırma
                if (_env.IsDevelopment())
                {
                    string detay = ex.InnerException != null ? $"{ex.Message} | {ex.InnerException.Message}" : ex.Message;
                    return (false, $"E-posta gönderilemedi: {detay}");
                }

                return (false, GenelHataMesaji);
            }
        }
    }
}
