using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.Services;

namespace MuhasebeAsistanMVC.Extensions
{
    /// <summary>
    /// Yönetim (Admin) modülüne ait repository ve servislerin DI kayıtlarını toplar.
    /// <see cref="UygulamaServisleriExtensions.AddUygulamaAltyapisi"/> içinden çağrılır.
    /// </summary>
    public static class YonetimModuluExtensions
    {
        /// <summary>
        /// Admin dashboard, kullanıcı yönetimi ve ortak kategori yönetiminin repository ve servislerini
        /// <c>Scoped</c> yaşam süresiyle DI konteynerine kaydeder.
        /// </summary>
        public static IServiceCollection AddYonetimModulu(this IServiceCollection services)
        {
            services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();
            services.AddScoped<IAdminKullaniciRepository, AdminKullaniciRepository>();
            services.AddScoped<IAdminKategoriRepository, AdminKategoriRepository>();
            services.AddScoped<IAdminService, AdminService>();

            return services;
        }
    }
}
