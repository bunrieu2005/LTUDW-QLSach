using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize(Roles = "admin")]
    public class BookCopyController : Controller
    {
        private readonly BookCopyService _service;

        public BookCopyController(BookCopyService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index(int bookId)
        {
            var page = await _service.GetPageAsync(bookId);
            if (page == null) return NotFound();
            return View(page);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(BookCopyInputDTO input)
        {
            try
            {
                await _service.AddAsync(input);
                TempData["SuccessMessage"] = "Đã thêm bản sao.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { bookId = input.BookId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int bookId, int copyId)
        {
            try
            {
                await _service.DeleteAsync(copyId);
                TempData["SuccessMessage"] = "Đã xóa bản sao.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { bookId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int bookId, int copyId, string status)
        {
            try
            {
                await _service.SetStatusAsync(copyId, status);
                TempData["SuccessMessage"] = "Đã cập nhật trạng thái.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { bookId });
        }
    }
}