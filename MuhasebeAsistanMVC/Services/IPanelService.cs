using MuhasebeAsistanMVC.ViewModels;

namespace MuhasebeAsistanMVC.Services
{
    /// <summary>
    /// Kullanıcı ana paneli (Dashboard) iş mantığı sözleşmesi.
    /// Veritabanından gelen özetleri, eksik ayları sıfırla tamamlanmış 6 aylık grafik verisini ve
    /// son kayıtları tek bir <see cref="DashboardViewModel"/> içinde birleştirir.
    /// </summary>
    public interface IPanelService
    {
        /// <summary>Oturumdaki kullanıcı için tüm Dashboard verilerini hazırlar.</summary>
        Task<DashboardViewModel> DashboardGetirAsync(int kullaniciId);
    }
}
