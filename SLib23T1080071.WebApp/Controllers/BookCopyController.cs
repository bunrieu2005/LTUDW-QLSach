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
        public async Task<IActionResult> AddMany(BookCopyInputDTO input, string? barcodes)
        {
            try
            {
                var result = await _service.AddManyAsync(input, barcodes);
                if (result.Affected > 0)
                    TempData["SuccessMessage"] = $"Đã thêm {result.Affected} bản sao.";
                if (result.Skipped.Count > 0)
                    TempData["ErrorMessage"] = $"Bỏ qua {result.Skipped.Count} mã vạch đã tồn tại: {Preview(result.Skipped)}";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { bookId = input.BookId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMany(int bookId, int[]? copyIds)
        {
            try
            {
                var result = await _service.DeleteManyAsync(bookId, copyIds);
                if (result.Affected > 0)
                    TempData["SuccessMessage"] = $"Đã xóa {result.Affected} bản sao.";
                if (result.Skipped.Count > 0)
                    TempData["ErrorMessage"] = $"Không xóa {result.Skipped.Count} bản sao đang mượn hoặc đã có lịch sử mượn " +
                                               $"(hãy chuyển sang Thanh lý): {Preview(result.Skipped)}";
                if (result.Affected == 0 && result.Skipped.Count == 0)
                    TempData["ErrorMessage"] = "Không có bản sao nào được xóa.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { bookId });
        }

        /// <summary>Hiển thị tối đa 10 mã vạch trong thông báo.</summary>
        private static string Preview(List<string> barcodes) =>
            string.Join(", ", barcodes.Take(10)) + (barcodes.Count > 10 ? $", ... (+{barcodes.Count - 10})" : "");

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