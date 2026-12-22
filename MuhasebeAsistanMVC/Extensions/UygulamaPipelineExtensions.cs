using MuhasebeAsistanMVC.Data;

namespace MuhasebeAsistanMVC.Extensions
{
    /// <summary>
    /// HTTP istek hattı (middleware pipeline) ile ilgili uzantılar: güvenlik başlıkları, önbellek politikası ve açılış hazırlığı.
    /// </summary>
    public static class UygulamaPipelineExtensions
    {
        /// <summary>
        /// Tüm yanıtlara (statik dosyalar dahil) tarayıcı güvenlik başlıklarını ekler:
        /// clickjacking koruması, MIME sniffing engeli, referrer kısıtı, izin politikası ve Content-Security-Policy.
        /// Statik dosya middleware'inden ÖNCE çağrılmalıdır.
        /// </summary>
        public static IApplicationBuilder UseGuvenlikBasliklari(this IApplicationBuilder app, bool gelistirmeOrtami)
        {
            string csp = string.Join("; ", new[]
            {
                "default-src 'self'",
                // Sayfalarda satır içi betik/onclick kullanımı olduğu için 'unsafe-inline' gerekli; Chart.js CDN'den yükleniyor
                "script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net",
                "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com https://cdn.jsdelivr.net",
                "font-src 'self' https://fonts.gstatic.com https://cdn.jsdelivr.net data:",
                "img-src 'self' data:",
                // Geliştirmede tarayıcı yenileme (hot reload) websocket bağlantısına izin verilir
                gelistirmeOrtami ? "connect-src 'self' ws: wss: http://localhost:* https://localhost:*" : "connect-src 'self'",
                "object-src 'none'",
                "base-uri 'self'",
                "form-action 'self'",
                "frame-ancestors 'none'"
            });

            return app.Use(async (context, next) =>
            {
                var headers = context.Response.Headers;
                headers["X-Frame-Options"] = "DENY";
                headers["X-Content-Type-Options"] = "nosniff";
                headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
                headers["Content-Security-Policy"] = csp;
                await next();
            });
        }

        /// <summary>
        /// Dinamik (MVC) sayfaların tarayıcı önbelleğine alınmasını engeller; çıkış yaptıktan sonra geri tuşuyla
        /// hassas verilerin görünmesinin önüne geçer. Statik dosyalar bu noktaya gelmeden yanıtlandığı için etkilenmez
        /// (bu yüzden <c>UseStaticFiles</c>'tan SONRA çağrılmalıdır).
        /// </summary>
        public static IApplicationBuilder UseSayfaOnbellegiKapali(this IApplicationBuilder app)
        {
            return app.Use(async (context, next) =>
            {
                context.Response.OnStarting(() =>
                {
                    var headers = context.Response.Headers;
                    if (!headers.ContainsKey("Cache-Control"))
                    {
                        headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
                        headers["Pragma"] = "no-cache";
                        headers["Expires"] = "0";
                    }
                    return Task.CompletedTask;
                });
                await next();
            });
        }

        /// <summary>
        /// Uygulama açılırken bir kez çalışan veritabanı hazırlığı:
        /// demo kullanıcıların şifrelerini hash'ler ve doğrulama kodu kolonunun yeterince geniş olmasını güvenceye alır.
        /// </summary>
        public static async Task VeritabaniniHazirlaAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
            await initializer.DemoSifreleriHashleAsync();
            await initializer.DogrulamaKoduKolonunuGuvenceyeAlAsync();
        }
    }
}

