using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MuhasebeAsistanMVC.Data;
using MuhasebeAsistanMVC.Filters;
using MuhasebeAsistanMVC.Repositories;

namespace MuhasebeAsistanMVC.Extensions
{
    /// <summary>
    /// <c>Program.cs</c>'i sade tutmak için servis kayıtlarını konularına göre gruplayan uzantı metotları.
    /// Her metot tek bir sorumluluğu (altyapı, oturum güvenliği, istek sınırlama) üstlenir.
    /// </summary>
    public static class UygulamaServisleriExtensions
    {
        /// <summary>
        /// Uygulamanın ortak altyapısını ve tüm iş modüllerini DI konteynerine ekler.
        /// Her modülün kendi kayıtları kendi <c>*ModuluExtensions</c> dosyasında tutulur.
        /// </summary>
        public static IServiceCollection AddUygulamaAltyapisi(this IServiceCollection services)
        {
            // Veritabanı erişimi: bağlantı dizesini tutan hafif bir sınıf olduğu için tek örnek yeterli
            services.AddSingleton<IDbHelper, DbHelper>();

            // Üst çubuktaki bildirim rozetini hesaplayan filtre (UserBaseController'da [ServiceFilter] ile kullanılır)
            services.AddScoped<YaklasanBildirimFilter>();

            // İş modülleri
            services.AddKimlikModulu();
            services.AddCariHatirlaticiModulu();
            services.AddIslemPanelModulu();
            services.AddYonetimModulu();
            services.AddAsistanModulu();

            return services;
        }

        /// <summary>
        /// Çerez tabanlı oturumu ve çerez güvenliğini yapılandırır:
        /// HttpOnly + SameSite, Secure politikası (canlıda her zaman, geliştirmede isteğe göre),
        /// pasife alınan kullanıcının oturumunun anında düşürülmesi ve CSRF/TempData çerezlerinin korunması.
        /// </summary>
        public static IServiceCollection AddGuvenliOturum(this IServiceCollection services, IWebHostEnvironment env)
        {
            // Canlıda çerezler yalnızca HTTPS üzerinden gider. Geliştirmede http://localhost profili de çalışsın diye isteğe göre.
            var cerezGuvenligi = env.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;

            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/Auth/Login";
                    options.LogoutPath = "/Auth/Logout";
                    options.AccessDeniedPath = "/Auth/AccessDenied";
                    options.ExpireTimeSpan = TimeSpan.FromHours(2);
                    options.SlidingExpiration = true;
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.SecurePolicy = cerezGuvenligi;
                    options.Cookie.Name = "MuhasebeAsistan.Auth";

                    options.Events = new CookieAuthenticationEvents
                    {
                        OnValidatePrincipal = AktiflikKontrolEtAsync
                    };
                });

            services.AddAuthorization();

            // CSRF (antiforgery) çerezi de aynı Secure politikasını kullansın
            services.AddAntiforgery(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = cerezGuvenligi;
            });

            // TempData çerezi (mesajlar ve şifre kurtarma token'ları burada taşınır)
            services.Configure<CookieTempDataProviderOptions>(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = cerezGuvenligi;
            });

            return services;
        }

        /// <summary>
        /// Brute-force ve otomatik saldırılara karşı kimlik doğrulama uç noktalarına IP bazlı istek sınırı koyar.
        /// Yalnızca hassas yollara yapılan POST istekleri sınırlanır (dakikada 10); diğer tüm istekler serbesttir.
        /// Sınır aşılırsa 429 ve Türkçe bir uyarı döner.
        /// </summary>
        public static IServiceCollection AddIstekSiniri(this IServiceCollection services)
        {
            var hassasYollar = new[]
            {
                "/Auth/Login", "/Auth/Register", "/Auth/SifremiUnuttum",
                "/Auth/KodDogrula", "/Auth/YeniSifreBelirle", "/Profil/HesabiSil"
            };

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    bool hassasMi = HttpMethods.IsPost(httpContext.Request.Method) &&
                        hassasYollar.Any(y => httpContext.Request.Path.Equals(y, StringComparison.OrdinalIgnoreCase));

                    if (!hassasMi)
                        return RateLimitPartition.GetNoLimiter("serbest");

                    // Sayaç IP başına tutulur: aynı adresten gelen denemeler aynı kovaya düşer
                    string ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "bilinmeyen";
                    return RateLimitPartition.GetFixedWindowLimiter($"auth:{ip}", _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    });
                });

                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var bekleme))
                        context.HttpContext.Response.Headers.RetryAfter = ((int)bekleme.TotalSeconds).ToString();

                    await context.HttpContext.Response.WriteAsync(
                        "Çok fazla deneme yaptınız. Lütfen bir dakika bekleyip tekrar deneyin.", token);
                };
            });

            return services;
        }

        /// <summary>
        /// Anlık oturum iptali: her kimlikli istekte kullanıcının hâlâ aktif olup olmadığına bakılır.
        /// Admin bir kullanıcıyı pasife aldığında (veya sildiğinde) o kullanıcının çerezi bir sonraki istekte geçersiz sayılır,
        /// çerezin süresinin dolmasını beklemek gerekmez.
        /// </summary>
        private static async Task AktiflikKontrolEtAsync(CookieValidatePrincipalContext context)
        {
            var idDegeri = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            bool aktif = false;
            if (int.TryParse(idDegeri, out int kullaniciId))
            {
                var kullaniciRepository = context.HttpContext.RequestServices.GetRequiredService<IKullaniciRepository>();
                aktif = await kullaniciRepository.AktifMiAsync(kullaniciId);
            }

            if (!aktif)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        }
    }
}

