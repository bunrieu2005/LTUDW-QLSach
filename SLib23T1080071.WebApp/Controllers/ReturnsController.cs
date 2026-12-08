using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080001.BusinessLayer;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize(Roles = "admin")]
    public class ReturnsController : Controller
    {
        private readonly LoanService _loans;
        private readonly ReturnService _returns;

        public ReturnsController(LoanService loans, ReturnService returns)
        {
            _loans = loans;
            _returns = returns;
        }

        public async Task<IActionResult> Index(string? keyword)
        {
            var rows = await _loans.ListBorrowingAsync();
            var key = keyword?.Trim();
            if (!string.IsNullOrEmpty(key))
            {
                rows = rows.Where(x =>
                    x.LoanCode.Contains(key, StringComparison.OrdinalIgnoreCase) ||
                    x.FullName.Contains(key, StringComparison.OrdinalIgnoreCase) ||
                    x.Barcode.Contains(key, StringComparison.OrdinalIgnoreCase));
            }
            ViewData["Keyword"] = key;
            return View(rows);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int loanItemId, string condition)
        {
            try
            {
                await _returns.ReturnAsync(loanItemId, condition);
                TempData["Message"] = "Trả sách thành công.";
            }
            catch (Exception ex)
            {
                TempData["Message"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}