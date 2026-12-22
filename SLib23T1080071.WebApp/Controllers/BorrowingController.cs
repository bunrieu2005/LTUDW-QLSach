using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.WebApp.Controllers
{
    /// <summary>Nghiệp vụ MƯỢN SÁCH: tra cứu độc giả, lập phiếu mượn, xem / in / hủy phiếu.</summary>
    [Authorize(Roles = "admin")]
    public class BorrowingController : Controller
    {
        private readonly LoanService _service;
        private readonly ILogger<BorrowingController> _logger;

        public BorrowingController(LoanService service, ILogger<BorrowingController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>Trang mượn sách: tra cứu độc giả (memberCode) + danh sách phiếu mượn (lọc, phân trang).</summary>
        public async Task<IActionResult> Index(string? memberCode, string? keyword, string? status, int page = 1)
        {
            var model = new BorrowPageDTO { MemberCode = memberCode?.Trim() };
            if (!string.IsNullOrWhiteSpace(memberCode))
            {
                model.Member = await _service.GetMemberLoanInfoAsync(memberCode);
                model.MemberNotFound = model.Member == null;
            }
            model.Loans = await _service.ListLoansAsync(keyword, status, page);
            return View(model);
        }

        /// <summary>Lập phiếu mượn cho một độc giả với một hoặc nhiều mã vạch.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Borrow(string? memberCode, string? barcodes,
                                                DateTime? borrowDate, DateTime? dueDate, string? notes)
        {
            try
            {
                int loanId = await _service.BorrowAsync(memberCode, barcodes, borrowDate, dueDate, notes);
                TempData.SetSuccess("Lập phiếu mượn thành công.");
                return RedirectToAction(nameof(Details), new { id = loanId });
            }
            catch (Exception ex)
            {
                TempData.SetError(ex, _logger);
                // Giữ lại dữ liệu đã nhập để thủ thư không phải quét lại.
                TempData["Barcodes"] = barcodes;
                TempData["Notes"] = notes;
                TempData["BorrowDate"] = borrowDate?.ToString("yyyy-MM-dd");
                TempData["DueDate"] = dueDate?.ToString("yyyy-MM-dd");
                return RedirectToAction(nameof(Index), new { memberCode });
            }
        }

        /// <summary>Xem / in chi tiết phiếu mượn.</summary>
        public async Task<IActionResult> Details(int id)
        {
            var loan = await _service.GetLoanAsync(id);
            if (loan == null)
            {
                TempData[FlashMessages.ErrorKey] = "Không tìm thấy phiếu mượn.";
                return RedirectToAction(nameof(Index));
            }
            loan.Renewal = await _service.GetRenewalInfoAsync(loan);
            return View(loan);
        }

        /// <summary>Gia hạn các cuốn được tick trong phiếu (mỗi cuốn một hạn mới), xong thì mở trang in lại phiếu.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Renew(int id, int[]? loanItemIds, Dictionary<int, DateTime?>? dueDates)
        {
            try
            {
                await _service.RenewLoanAsync(id, loanItemIds, dueDates);
                TempData.SetSuccess($"Đã gia hạn {loanItemIds!.Distinct().Count()} cuốn.");
                return RedirectToAction(nameof(Print), new { id });
            }
            catch (Exception ex)
            {
                TempData.SetError(ex, _logger);
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        /// <summary>Trang in phiếu mượn (không dùng layout chung, khổ A5, tự mở hộp thoại in).</summary>
        public async Task<IActionResult> Print(int id)
        {
            var loan = await _service.GetLoanAsync(id);
            if (loan == null)
            {
                TempData[FlashMessages.ErrorKey] = "Không tìm thấy phiếu mượn.";
                return RedirectToAction(nameof(Index));
            }
            return View(loan);
        }

        /// <summary>API (JSON) cho ô tìm khi lập phiếu: theo mã vạch / tên / tác giả / ISBN, hoặc các bản sao của một đầu sách.</summary>
        [HttpGet]
        public async Task<IActionResult> SearchBooks(string? q, int? bookId)
        {
            return Json(await _service.SearchForLoanAsync(q, bookId));
        }

        /// <summary>API (JSON) kiểm tra một mã vạch vừa quét có cho mượn được không.</summary>
        [HttpGet]
        public async Task<IActionResult> LookupCopy(string? barcode)
        {
            return Json(await _service.LookupCopyAsync(barcode));
        }

        /// <summary>Hủy phiếu lập nhầm (trong ngày, chưa trả cuốn nào).</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string? reason)
        {
            try
            {
                await _service.CancelLoanAsync(id, reason);
                TempData.SetSuccess("Đã hủy phiếu mượn, các bản sao đã trở về trạng thái Sẵn sàng.");
            }
            catch (Exception ex)
            {
                TempData.SetError(ex, _logger);
            }
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
