using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080001.BusinessLayer;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize(Roles = "admin")]
    public class BorrowingController : Controller
    {
        private readonly LoanService _service;

        public BorrowingController(LoanService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _service.ListBorrowingAsync());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Borrow(string memberCode, string barcode)
        {
            try
            {
                await _service.BorrowAsync(memberCode, barcode);
                TempData["Message"] = "Cho mượn thành công.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}