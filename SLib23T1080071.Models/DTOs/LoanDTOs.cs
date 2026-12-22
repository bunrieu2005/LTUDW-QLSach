using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace SLib23T1080001.Models.DTOs
{
    /// <summary>
    /// Một dòng chi tiết mượn (LoanItems) kèm thông tin phiếu, độc giả, bản sao và đầu sách.
    /// Dùng cho: danh sách sách đang mượn, màn hình trả sách, chi tiết phiếu mượn.
    /// </summary>
    public class LoanItemRowDTO
    {
        public int LoanItemId { get; set; }
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = "";
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = "";
        public string FullName { get; set; } = "";
        public int BookCopyId { get; set; }
        public string Barcode { get; set; } = "";

        /// <summary>Tình trạng vật lý hiện tại của bản sao (lúc cho mượn).</summary>
        public string CopyCondition { get; set; } = "";
        public int BookId { get; set; }
        public string Title { get; set; } = "";
        public DateTime BorrowedAt { get; set; }
        public DateTime DueAt { get; set; }
        public DateTime? ReturnedAt { get; set; }
        public string ItemStatus { get; set; } = "";
        public string? ReturnCondition { get; set; }
        public string? Notes { get; set; }

        /// <summary>
        /// Số lần cuốn này đã gia hạn trong lượt mượn. CSDL không có cột riêng nên đếm từ các dòng
        /// "Gia hạn lần N ngày ..." mà hệ thống ghi vào LoanItems.Notes mỗi lần gia hạn.
        /// </summary>
        public int RenewalCount => Regex.Matches(Notes ?? "", @"Gia hạn lần \d+ ngày \d{2}/\d{2}/\d{4}:").Count;

        /// <summary>
        /// Số ngày trễ hạn. Đang mượn: tính đến hôm nay; đã trả/báo mất: tính đến ngày trả.
        /// Hạn trả là cả ngày DueAt, nên trả trong ngày DueAt vẫn là đúng hạn.
        /// </summary>
        public int OverdueDays
        {
            get
            {
                var end = ItemStatus == "Borrowed" ? DateTime.Today : (ReturnedAt ?? DateTime.Today).Date;
                return Math.Max(0, (end - DueAt.Date).Days);
            }
        }
    }

    /// <summary>Thông tin độc giả phục vụ việc lập phiếu mượn, kèm các lý do không được mượn (nếu có).</summary>
    public class MemberLoanInfoDTO
    {
        public int MemberId { get; set; }
        public string MemberCode { get; set; } = "";
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public string MemberStatus { get; set; } = "";
        public DateTime RegisteredAt { get; set; }
        public DateTime? ExpiredAt { get; set; }
        public string TypeName { get; set; } = "";
        public bool TypeIsActive { get; set; }
        public int MaxActiveLoans { get; set; }
        public int LoanPeriodDays { get; set; }
        public int MaxRenewals { get; set; }

        /// <summary>Các bản sao độc giả đang mượn (chưa trả).</summary>
        public List<LoanItemRowDTO> CurrentItems { get; set; } = new();

        /// <summary>Các lý do khiến độc giả không được mượn thêm. Rỗng = được mượn.</summary>
        public List<string> Blockers { get; set; } = new();

        public int BorrowingCount => CurrentItems.Count;
        public int OverdueCount => CurrentItems.Count(x => x.OverdueDays > 0);
        public int RemainingSlots => Math.Max(0, MaxActiveLoans - BorrowingCount);
        public bool CanBorrow => Blockers.Count == 0;
    }

    /// <summary>Thông tin bản sao khi kiểm tra trước lúc cho mượn.</summary>
    public class CopyForLoanDTO
    {
        public int BookCopyId { get; set; }
        public string Barcode { get; set; } = "";
        public string CopyStatus { get; set; } = "";
        public int BookId { get; set; }
        public string Title { get; set; } = "";
        public bool BookIsActive { get; set; }
        public string? LocationName { get; set; }

        /// <summary>Lần trả gần nhất của bản sao (không tính phiếu đã hủy); null nếu chưa từng được mượn.</summary>
        public DateTime? LastReturnedAt { get; set; }
    }

    /// <summary>Kết quả tìm sách nhanh khi lập phiếu (mỗi đầu sách một dòng).</summary>
    public class BookForLoanDTO
    {
        public int BookId { get; set; }
        public string Title { get; set; } = "";
        public string? ISBN { get; set; }
        public string? Authors { get; set; }
        public int AvailableCount { get; set; }
    }

    /// <summary>Kết quả của ô tìm khi lập phiếu: các bản sao khớp mã vạch và các đầu sách khớp tên / tác giả / ISBN.</summary>
    public class LoanSearchResultDTO
    {
        public List<CopyLookupDTO> Copies { get; set; } = new();
        public List<BookForLoanDTO> Books { get; set; } = new();
    }

    /// <summary>Kết quả kiểm tra nhanh một mã vạch (khi quét) trước lúc thêm vào phiếu.</summary>
    public class CopyLookupDTO
    {
        public bool Found { get; set; }
        public bool CanLend { get; set; }
        public string Barcode { get; set; } = "";
        public int BookId { get; set; }
        public string Title { get; set; } = "";
        public string? LocationName { get; set; }

        /// <summary>Lý do không cho mượn (khi CanLend = false).</summary>
        public string? Message { get; set; }
    }

    /// <summary>Một dòng trong danh sách phiếu mượn.</summary>
    public class LoanSummaryDTO
    {
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = "";
        public string MemberCode { get; set; } = "";
        public string FullName { get; set; } = "";
        public string? MemberPhone { get; set; }
        public string MemberTypeName { get; set; } = "";
        public DateTime BorrowedAt { get; set; }
        public string LoanStatus { get; set; } = "";
        public string? Notes { get; set; }
        public int TotalItems { get; set; }
        public int BorrowingItems { get; set; }
        public int LostItems { get; set; }
        public int OverdueItems { get; set; }

        /// <summary>Ngày LẬP phiếu (có thể sau ngày mượn nếu là phiếu nhập bù).</summary>
        public DateTime CreatedDate => GetCreatedDate(LoanCode, BorrowedAt);

        /// <summary>
        /// CSDL không có cột ngày lập phiếu, nhưng mã phiếu có dạng PMyyyyMMddHHmmss... nên lấy từ đó;
        /// mã không đúng dạng thì coi ngày lập là ngày mượn.
        /// </summary>
        public static DateTime GetCreatedDate(string loanCode, DateTime borrowedAt) =>
            loanCode.Length >= 10 && loanCode.StartsWith("PM", StringComparison.Ordinal)
            && DateTime.TryParseExact(loanCode.Substring(2, 8), "yyyyMMdd", CultureInfo.InvariantCulture,
                                      DateTimeStyles.None, out var created)
                ? created
                : borrowedAt.Date;
    }

    /// <summary>Một cuốn đang mượn trong form gia hạn.</summary>
    public class RenewalItemDTO
    {
        public LoanItemRowDTO Item { get; set; } = new();

        /// <summary>Hạn trả mới muộn nhất được phép chọn.</summary>
        public DateTime MaxDueDate { get; set; }

        /// <summary>Lý do riêng cuốn này không gia hạn được; null = được.</summary>
        public string? Blocker { get; set; }
    }

    /// <summary>Hạn trả mới của một cuốn. ExpectedNotes là ghi chú lúc kiểm tra, để phát hiện người khác vừa sửa.</summary>
    public class RenewalChangeDTO
    {
        public int LoanItemId { get; set; }
        public DateTime NewDueDate { get; set; }
        public string? ExpectedNotes { get; set; }
        public string NewNotes { get; set; } = "";
    }

    /// <summary>Thông tin để hiển thị form gia hạn của một phiếu.</summary>
    public class RenewalInfoDTO
    {
        public int MaxRenewals { get; set; }

        /// <summary>Các cuốn còn đang mượn trong phiếu.</summary>
        public List<RenewalItemDTO> Items { get; set; } = new();

        /// <summary>Các lý do chung (thẻ, sách quá hạn...) khiến không cuốn nào được gia hạn.</summary>
        public List<string> Blockers { get; set; } = new();
        public bool CanRenew => Blockers.Count == 0 && Items.Any(x => x.Blocker == null);
    }

    /// <summary>Chi tiết một phiếu mượn (dùng cho trang xem/in phiếu).</summary>
    public class LoanDetailDTO
    {
        public LoanSummaryDTO Header { get; set; } = new();
        public List<LoanItemRowDTO> Items { get; set; } = new();

        /// <summary>Thông tin gia hạn (chỉ có ở trang chi tiết); null khi phiếu không còn cuốn nào đang mượn.</summary>
        public RenewalInfoDTO? Renewal { get; set; }

        /// <summary>Chỉ hủy được phiếu lập trong hôm nay, còn Active và chưa trả cuốn nào.</summary>
        public bool CanCancel =>
            Header.LoanStatus == "Active"
            && Header.CreatedDate == DateTime.Today
            && Items.Count > 0
            && Items.All(x => x.ItemStatus == "Borrowed");
    }

    /// <summary>Kết quả phân trang danh sách phiếu mượn.</summary>
    public class LoanListDTO
    {
        public List<LoanSummaryDTO> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public string? Keyword { get; set; }
        public string? Status { get; set; }
        public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    }

    /// <summary>Dữ liệu cho trang Mượn sách.</summary>
    public class BorrowPageDTO
    {
        public string? MemberCode { get; set; }

        /// <summary>null khi chưa tra cứu hoặc không tìm thấy độc giả.</summary>
        public MemberLoanInfoDTO? Member { get; set; }
        public bool MemberNotFound { get; set; }
        public LoanListDTO Loans { get; set; } = new();
    }

    /// <summary>Dữ liệu cho trang Trả sách.</summary>
    public class ReturnPageDTO
    {
        public string? Keyword { get; set; }
        public bool OverdueOnly { get; set; }

        /// <summary>Các phiếu vừa có sách được trả / báo mất, để in lại phiếu; rỗng khi mở trang bình thường.</summary>
        public List<LoanSummaryDTO> UpdatedLoans { get; set; } = new();

        /// <summary>Các cuốn đang mượn của trang hiện tại.</summary>
        public List<LoanItemRowDTO> Items { get; set; } = new();

        /// <summary>Tổng số cuốn khớp điều kiện lọc (tất cả các trang).</summary>
        public int TotalCount { get; set; }
        public int OverdueCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    }

    /// <summary>Kết quả của một lượt trả (hoặc báo mất) cho từng bản sao.</summary>
    public class ReturnedItemDTO
    {
        public int LoanItemId { get; set; }
        public int LoanId { get; set; }
        public string LoanCode { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string Title { get; set; } = "";
        public DateTime DueAt { get; set; }
        public DateTime ReturnedAt { get; set; }
        public int OverdueDays => Math.Max(0, (ReturnedAt.Date - DueAt.Date).Days);
    }
}
