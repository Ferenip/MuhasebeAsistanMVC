using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.Repositories;
using MuhasebeAsistanMVC.Services;

namespace MuhasebeAsistanMVC.Extensions
{
    /// <summary>
    /// Kimlik modülünün (giriş, kayıt, şifre kurtarma, profil, e-posta, doğrulama kodu ve açılış hazırlığı)
    /// bağımlılık enjeksiyonu (DI) kayıtlarını tek noktada toplar.
    /// </summary>
    public static class KimlikModuluExtensions
    {
        /// <summary>
        /// Kimlik modülüne ait tüm repository, servis ve başlangıç yardımcılarını DI konteynerine kaydeder.
        /// <see cref="ISifrePolitikasiService"/> durum tutmadığı için Singleton, diğer bileşenler Scoped eklenir.
        /// </summary>
        public static IServiceCollection AddKimlikModulu(this IServiceCollection services)
        {
            // Repository katmanı (ADO.NET / SQL)
            services.AddScoped<IKullaniciRepository, KullaniciRepository>();
            services.AddScoped<IDogrulamaKoduRepository, DogrulamaKoduRepository>();
            services.AddScoped<IProfilRepository, ProfilRepository>();

            // Servis katmanı (iş kuralları ve güvenlik bileşenleri)
            services.AddSingleton<ISifrePolitikasiService, SifrePolitikasiService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IDogrulamaKoduService, DogrulamaKoduService>();
            services.AddScoped<ISifreKurtarmaTokenService, SifreKurtarmaTokenService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IProfilService, ProfilService>();

            // Açılış şema ve demo veri hazırlığı
            services.AddScoped<DatabaseInitializer>();

            return services;
        }
    }
}
