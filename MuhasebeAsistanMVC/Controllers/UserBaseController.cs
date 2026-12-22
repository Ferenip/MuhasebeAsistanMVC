using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Filters;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// "Kullanici" rolündeki işletme sahiplerinin eriştiği tüm controller'ların ortak tabanı.
    /// <list type="bullet">
    /// <item>Yalnızca <c>Kullanici</c> rolüne açıktır (Admin bu sayfalara giremez).</item>
    /// <item>Üst bardaki "yaklaşan ödeme" zil rozetini her action'dan önce hesaplayan filtreyi devreye alır.</item>
    /// <item>Oturumdaki kullanıcının id'sini tek yerden verir; böylece controller'lar id'yi asla formdan/URL'den almaz (IDOR koruması).</item>
    /// </list>
    /// Bu sınıf veritabanına doğrudan erişmez; veri işleri servis katmanına aittir.
    /// </summary>
    [Authorize(Roles = "Kullanici")]
    [ServiceFilter(typeof(YaklasanBildirimFilter))]
    public abstract class UserBaseController : Controller
    {
        /// <summary>Çerezdeki kimlik bilgisinden okunan, giriş yapmış kullanıcının <c>KullaniciId</c> değeri.</summary>
        protected int OturumKullaniciId =>
            int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}