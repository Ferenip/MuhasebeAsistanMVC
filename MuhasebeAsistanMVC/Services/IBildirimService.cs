namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Vadesi yaklaşan veya geçmiş ödeme hatırlatıcıları için otomatik/manuel e-posta bildirimi sözleşmesi.
    /// </summary>
    public interface IBildirimService
    {
        /// <summary>
        /// Kullanıcının ödenmemiş, bildirim zamanı gelmiş ve henüz maili gönderilmemiş borçlarını tarar;
        /// her biri için hatırlatma e-postası gönderip <c>MailGonderildiMi</c> bayrağını işaretler.
        /// </summary>
        /// <returns>Başarıyla gönderilen mail sayısı ve SMTP hatası oluştuysa hata mesajı.</returns>
        Task<(int GonderilenSayisi, string? HataMesaji)> YaklasanBorcMailleriniGonderAsync(int kullaniciId);
    }
}
