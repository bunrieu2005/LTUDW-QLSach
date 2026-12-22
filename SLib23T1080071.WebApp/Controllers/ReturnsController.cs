using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.WebApp.Controllers
{
    /// <summary>Nghiệp vụ TRẢ SÁCH: quét các cuốn mang trả rồi xác nhận một lần; báo mất.</summary>
    [Authorize(Roles = "admin")]
    public class ReturnsController : Controller
    {
        private const string UpdatedLoansKey = "UpdatedLoanIds";

        private readonly ReturnService _service;
        private readonly LoanService _loanService;
        private readonly ILogger<ReturnsController> _logger;

        public ReturnsController(ReturnService service, LoanService loanService, ILogger<ReturnsController> logger)
        {
            _service = service;
            _loanService = loanService;
            _logger = logger;
        }

        /// <summary>Danh sách sách đang mượn, lọc theo từ khóa (mã phiếu, mã/tên độc giả, mã vạch, tên sách) và quá hạn.</summary>
        public async Task<IActionResult> Index(string? keyword, bool overdueOnly = false, int page = 1)
        {
            var model = await _service.GetPageAsync(keyword, overdueOnly, page);

            // Vừa trả / báo mất xong: hiện các phiếu vừa thay đổi để thủ thư in lại.
            foreach (var id in (TempData[UpdatedLoansKey] as string ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var loan = await _loanService.GetLoanAsync(int.Parse(id));
                if (loan != null) model.UpdatedLoans.Add(loan.Header);
            }
            return View(model);
        }

        /// <summary>API (JSON) cho ô quét mã / tìm cuốn đang mượn cần trả.</summary>
        [HttpGet]
        public async Task<IActionResult> Search(string? q)
        {
            var (exact, total, items) = await _service.SearchBorrowingAsync(q);
            return Json(new { exact, total, items });
        }

        /// <summary>Xác nhận trả các cuốn trong danh sách chờ, mỗi cuốn một tình trạng.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int[]? loanItemIds, Dictionary<int, string>? conditions,
                                                string? keyword, bool overdueOnly = false, int page = 1)
        {
            try
            {
                var items = await _service.ReturnAsync(loanItemIds, conditions);
                ReportReturned(items);
                TempData[UpdatedLoansKey] = string.Join(',', items.Select(x => x.LoanId).Distinct());
                TempData["ReturnDone"] = true;   // để trang xóa danh sách chờ trả
            }
            catch (Exception ex)
            {
                TempData.SetError(ex, _logger);
            }
            return BackToIndex(keyword, overdueOnly, page);
        }

        /// <summary>Báo mất một cuốn đang mượn.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportLost(int loanItemId, string? notes, string? keyword,
                                                    bool overdueOnly = false, int page = 1)
        {
            try
            {
                var item = await _service.ReportLostAsync(loanItemId, notes);
                TempData.SetSuccess($"Đã ghi nhận mất sách: {item.Barcode} – {item.Title} (phiếu {item.LoanCode}).");
                TempData[UpdatedLoansKey] = item.LoanId.ToString();
            }
            catch (Exception ex)
            {
                TempData.SetError(ex, _logger);
            }
            return BackToIndex(keyword, overdueOnly, page);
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

        private IActionResult BackToIndex(string? keyword, bool overdueOnly, int page) =>
            RedirectToAction(nameof(Index), new
            {
                keyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword,
                overdueOnly = overdueOnly ? true : (bool?)null,
                page = page > 1 ? page : (int?)null
            });
    }
}
