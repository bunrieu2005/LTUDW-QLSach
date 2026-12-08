using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            bool isAdmin = username == "sa";
            if (isAdmin && password != "123456")
            {
                ModelState.AddModelError("Error", "Sai mật khẩu");
                return View();
            }

            // sa có quyền admin, tài khoản khác không có quyền nghiệp vụ
            var roles = new List<string>();
            if (isAdmin)
            {
                roles.Add("admin");
                roles.Add(WebUserRoles.Employee);
            }

            WebUserData userData = new WebUserData()
            {
                UserId = username,
                UserName = username,
                DisplayName = username,
                Email = "admin@Slib.com",
                Roles = roles
            };

            await HttpContext.SignInAsync(userData.CreatePrincipal());
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}