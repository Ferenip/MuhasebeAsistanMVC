using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MuhasebeAsistanMVC.Models;

namespace MuhasebeAsistanMVC.Controllers
{
    /// <summary>
    /// Giriş gerektirmeyen genel sayfalar: tanıtım, gizlilik ve global hata sayfası.
    /// Uygulamanın açılış rotası <c>Auth/Login</c>'dir; bu controller yardımcı niteliğindedir.
    /// </summary>
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Canlı ortamda yakalanmamış hatalar buraya yönlendirilir (<c>UseExceptionHandler("/Home/Error")</c>).
        /// Hata sayfası önbelleğe alınmaz ve kullanıcıya yalnızca izleme (request) numarası gösterilir; teknik ayrıntı sızdırılmaz.
        /// </summary>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
