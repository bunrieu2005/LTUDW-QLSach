using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.WebApp.Controllers
{
    /// <summary>Nghiệp vụ TRẢ SÁCH: trả nhanh bằng mã vạch, trả nhiều cuốn, báo mất.</summary>
    [Authorize(Roles = "admin")]
    public class ReturnsController : Controller
    {
        private readonly ReturnService _service;
        private readonly ILogger<ReturnsController> _logger;

        public ReturnsController(ReturnService service, ILogger<ReturnsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>Danh sách sách đang mượn, lọc theo từ khóa (mã phiếu, mã/tên độc giả, mã vạch, tên sách) và quá hạn.</summary>
        public async Task<IActionResult> Index(string? keyword, bool overdueOnly = false)
        {
            return View(await _service.GetPageAsync(keyword, overdueOnly));
        }

        /// <summary>Trả nhanh: quét mã vạch của cuốn sách độc giả mang trả.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnByBarcode(string? barcode, string? condition, string? keyword, bool overdueOnly = false)
        {
            try
            {
                ReportReturned(await _service.ReturnByBarcodeAsync(barcode, condition));
            }
            catch (Exception ex)
            {
                TempData.SetError(ex, _logger);
            }
            return BackToIndex(keyword, overdueOnly);
        }

        /// <summary>Trả các cuốn được tích chọn trong danh sách, mỗi cuốn một tình trạng.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnMany(int[]? loanItemIds, Dictionary<int, string>? conditions,
                                                    string? keyword, bool overdueOnly = false)
        {
            try
            {
                ReportReturned(await _service.ReturnManyAsync(loanItemIds, conditions));
            }
            catch (Exception ex)
            {
                TempData.SetError(ex, _logger);
            }
            return BackToIndex(keyword, overdueOnly);
        }

        /// <summary>Báo mất một cuốn đang mượn.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportLost(int loanItemId, string? notes, string? keyword, bool overdueOnly = false)
        {
            try
            {
                var item = await _service.ReportLostAsync(loanItemId, notes);
                TempData.SetSuccess($"Đã ghi nhận mất sách: {item.Barcode} – {item.Title} (phiếu {item.LoanCode}).");
            }
            catch (Exception ex)
            {
                TempData.SetError(ex, _logger);
            }
            return BackToIndex(keyword, overdueOnly);
        }

        /// <summary>Thông báo kết quả trả: danh sách đã trả + cảnh báo các cuốn trả trễ hạn.</summary>
        private void ReportReturned(List<ReturnedItemDTO> items)
        {
            var lines = new List<string> { $"Đã nhận trả {items.Count} cuốn:" };
            lines.AddRange(items.Select(x => $"{x.Barcode} – {x.Title} (phiếu {x.LoanCode})"));
            TempData.SetSuccess(string.Join("\n", lines));

            var late = items.Where(x => x.OverdueDays > 0).ToList();
            if (late.Count > 0)
            {
                var warn = new List<string> { $"Có {late.Count} cuốn trả trễ hạn:" };
                warn.AddRange(late.Select(x => $"{x.Barcode}: hạn {x.DueAt:dd/MM/yyyy}, trễ {x.OverdueDays} ngày"));
                TempData.SetWarning(string.Join("\n", warn));
            }
        }

        private IActionResult BackToIndex(string? keyword, bool overdueOnly) =>
            RedirectToAction(nameof(Index), new
            {
                keyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword,
                overdueOnly = overdueOnly ? true : (bool?)null
            });
    }
}
