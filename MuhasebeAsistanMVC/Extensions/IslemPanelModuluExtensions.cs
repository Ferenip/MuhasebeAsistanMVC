using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.Services;

namespace MuhasebeAsistanMVC.Extensions
{
    /// <summary>
    /// Mali Hareketler (İşlemler), Kullanıcı Paneli (Dashboard) ve Excel Raporu modülünün
    /// repository ve servis bağımlılıklarını DI konteynerine kaydeden uzantı sınıfı.
    /// </summary>
    public static class IslemPanelModuluExtensions
    {
        /// <summary>İşlem, Kategori (kullanıcı tarafı), Panel ve Excel Raporu bileşenlerini Scoped olarak ekler.</summary>
        public static IServiceCollection AddIslemPanelModulu(this IServiceCollection services)
        {
            // Repository katmanı (yalnızca SQL / ADO.NET)
            services.AddScoped<IIslemRepository, IslemRepository>();
            services.AddScoped<IKategoriRepository, KategoriRepository>();
            services.AddScoped<IPanelRepository, PanelRepository>();
            services.AddScoped<IRaporRepository, RaporRepository>();

            // Servis katmanı (iş kuralları, doğrulama, grafik ve Excel üretimi)
            services.AddScoped<IIslemService, IslemService>();
            services.AddScoped<IPanelService, PanelService>();
            services.AddScoped<IExcelRaporService, ExcelRaporService>();

            return services;
        }
    }
}
