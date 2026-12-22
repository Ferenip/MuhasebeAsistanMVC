using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.Services;
using MuhasebeAsistanMVC.Services.Asistan;

namespace MuhasebeAsistanMVC.Extensions
{
    /// <summary>
    /// Finans Asistanı modülünün tüm bağımlılık (DI) kayıtlarını tek yerde toplayan uzantı sınıfı.
    /// <see cref="UygulamaServisleriExtensions.AddUygulamaAltyapisi"/> tarafından çağrılır.
    /// </summary>
    public static class AsistanModuluExtensions
    {
        /// <summary>
        /// Asistan modülünün repository, kural tabanlı analiz bileşenleri, cevap motoru ve ana servis kayıtlarını
        /// <c>Scoped</c> yaşam döngüsüyle DI konteynerine ekler.
        /// </summary>
        public static IServiceCollection AddAsistanModulu(this IServiceCollection services)
        {
            // Veri erişim katmanı (sohbet geçmişi + salt okunur finans özet sorguları)
            services.AddScoped<IAsistanRepository, AsistanRepository>();
            services.AddScoped<IAsistanVeriRepository, AsistanVeriRepository>();

            // Kural tabanlı analiz bileşenleri (AsistanCevapMotoru ayrıca Oncelik değerine göre sıralar)
            services.AddScoped<IAsistanAnalizi, BugunAnalizi>();
            services.AddScoped<IAsistanAnalizi, AyKarsilastirmaAnalizi>();
            services.AddScoped<IAsistanAnalizi, BorcAnalizi>();
            services.AddScoped<IAsistanAnalizi, KategoriAnalizi>();
            services.AddScoped<IAsistanAnalizi, CariAnalizi>();
            services.AddScoped<IAsistanAnalizi, TavsiyeAnalizi>();
            services.AddScoped<IAsistanAnalizi, GenelOzetAnalizi>();
            services.AddScoped<IAsistanAnalizi, GelirAnalizi>();
            services.AddScoped<IAsistanAnalizi, GiderAnalizi>();

            // Niyet yönlendirici ve ana uygulama servisi
            services.AddScoped<IAsistanCevapMotoru, AsistanCevapMotoru>();
            services.AddScoped<IFinansAsistaniService, FinansAsistaniService>();

            return services;
        }
    }
}
