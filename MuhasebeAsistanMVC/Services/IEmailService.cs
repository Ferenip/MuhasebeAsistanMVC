namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// SMTP üzerinden HTML e-posta gönderim sözleşmesi.
    /// Doğrulama kodu servisi ve ödeme hatırlatıcı bildirim servisi (<c>BildirimService</c>) bu arayüzü kullanır.
    /// </summary>
    public interface IEmailService
    {
        /// <summary>
        /// Belirtilen alıcıya HTML içerikli e-posta gönderir.
        /// Başarı durumunu ve kullanıcıya gösterilebilecek güvenli durum mesajını döner.
        /// </summary>
        Task<(bool Basarili, string Mesaj)> MailGonderAsync(string aliciEposta, string konu, string htmlIcerik);
    }
}
