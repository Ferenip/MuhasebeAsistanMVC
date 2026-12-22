using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.Services;

namespace MuhasebeAsistanMVC.Extensions
{
    /// <summary>
    /// Cari hesaplar, ödeme hatırlatıcıları ve e-posta bildirim modülünün bağımlılık (DI) kayıtları.
    /// <see cref="UygulamaServisleriExtensions.AddUygulamaAltyapisi"/> tarafından çağrılır.
    /// </summary>
    public static class CariHatirlaticiModuluExtensions
    {
        /// <summary>
        /// Cari ve ödeme hatırlatıcısı repository/servis çiftleri ile <see cref="IBildirimService"/> kaydını
        /// <c>Scoped</c> yaşam döngüsüyle DI konteynerine ekler.
        /// </summary>
        public static IServiceCollection AddCariHatirlaticiModulu(this IServiceCollection services)
        {
            // Cari hesaplar
            services.AddScoped<ICariRepository, CariRepository>();
            services.AddScoped<ICariService, CariService>();

            // Ödeme hatırlatıcıları ve yaklaşan borç bildirimleri
            services.AddScoped<IHatirlaticiRepository, HatirlaticiRepository>();
            services.AddScoped<IHatirlaticiService, HatirlaticiService>();
            services.AddScoped<IBildirimService, BildirimService>();

            return services;
        }
    }
}
