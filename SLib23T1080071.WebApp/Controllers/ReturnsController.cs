using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize(Roles = "admin")]
    public class ReturnsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}