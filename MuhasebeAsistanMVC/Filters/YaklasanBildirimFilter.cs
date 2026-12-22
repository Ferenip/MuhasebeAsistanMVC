using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MuhasebeAsistanMVC.Services;

namespace MuhasebeAsistanMVC.Filters
{
    /// <summary>
    /// Kullanıcı sayfalarının üst çubuğundaki zil ikonunda görünen "yaklaşan ödeme" sayısını hesaplar.
    /// Her action çalışmadan önce sayıyı <c>ViewBag.YaklasanBildirimSayisi</c> içine koyar; <c>_UserLayout.cshtml</c> bunu okur.
    /// Böylece her controller'ın bu sayıyı tek tek hesaplamasına gerek kalmaz.
    /// </summary>
    public class YaklasanBildirimFilter : IAsyncActionFilter
    {
        private readonly IHatirlaticiService _hatirlaticiService;

        public YaklasanBildirimFilter(IHatirlaticiService hatirlaticiService)
        {
            _hatirlaticiService = hatirlaticiService;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var kullaniciIdDegeri = context.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Oturum yoksa (veya kimlik bozuksa) sayı hesaplanmaz; yetki kontrolü zaten [Authorize] ile yapılır.
            if (context.HttpContext.User.Identity?.IsAuthenticated == true
                && int.TryParse(kullaniciIdDegeri, out int kullaniciId)
                && context.Controller is Controller controller)
            {
                controller.ViewBag.YaklasanBildirimSayisi =
                    await _hatirlaticiService.YaklasanBildirimSayisiAsync(kullaniciId);
            }

            await next();
        }
    }
}

