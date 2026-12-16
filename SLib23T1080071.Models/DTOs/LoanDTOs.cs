using System;
using System.Collections.Generic;
using System.Linq;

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
        public DateTime? ExpiredAt { get; set; }
        public string TypeName { get; set; } = "";
        public bool TypeIsActive { get; set; }
        public int MaxActiveLoans { get; set; }
        public int LoanPeriodDays { get; set; }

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
    }

    /// <summary>Kết quả tìm sách nhanh khi lập phiếu (mỗi đầu sách một dòng).</summary>
    public class BookForLoanDTO
    {
        public int BookId { get; set; }
        public string Title { get; set; } = "";
        public string? ISBN { get; set; }
        public string? Authors { get; set; }
        public int AvailableCount { get; set; }

        /// <summary>Mã vạch của một bản sao đang sẵn sàng (gợi ý để lấy sách); null nếu hết sách.</summary>
        public string? Barcode { get; set; }
        public string? LocationName { get; set; }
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
    }

    /// <summary>Chi tiết một phiếu mượn (dùng cho trang xem/in phiếu).</summary>
    public class LoanDetailDTO
    {
        public LoanSummaryDTO Header { get; set; } = new();
        public List<LoanItemRowDTO> Items { get; set; } = new();

        /// <summary>Chỉ hủy được phiếu lập trong hôm nay, còn Active và chưa trả cuốn nào.</summary>
        public bool CanCancel =>
            Header.LoanStatus == "Active"
            && Header.BorrowedAt.Date == DateTime.Today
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
        public List<LoanItemRowDTO> Items { get; set; } = new();
    }

    /// <summary>Kết quả của một lượt trả (hoặc báo mất) cho từng bản sao.</summary>
    public class ReturnedItemDTO
    {
        public int LoanItemId { get; set; }
        public string LoanCode { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string Title { get; set; } = "";
        public DateTime DueAt { get; set; }
        public DateTime ReturnedAt { get; set; }
        public int OverdueDays => Math.Max(0, (ReturnedAt.Date - DueAt.Date).Days);
    }
}
