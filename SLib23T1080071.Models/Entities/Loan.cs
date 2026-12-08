using System;

/// <summary>
/// Đại diện cho một phiếu mượn sách của độc giả.
/// Phiếu mượn có thể chứa nhiều dòng chi tiết LoanItem.
/// Ánh xạ với bảng dbo.Loans.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class Loan
    {
        /// <summary>Mã định danh duy nhất của phiếu mượn.</summary>
        public int LoanId { get; set; }

        /// <summary>Mã phiếu mượn duy nhất dùng để tra cứu.</summary>
        public string LoanCode { get; set; } = string.Empty;

        /// <summary>Mã độc giả thực hiện lượt mượn.</summary>
        public int MemberId { get; set; }

        /// <summary>Mã nhân viên xử lý phiếu mượn; null nếu chưa gán nhân viên.</summary>
        public int? EmployeeId { get; set; }

        /// <summary>Thời điểm lập hoặc bắt đầu phiếu mượn.</summary>
        public DateTime BorrowedAt { get; set; }

        /// <summary>Trạng thái phiếu mượn, ví dụ Active, Completed hoặc Cancelled.</summary>
        public string LoanStatus { get; set; } = "Active";

        /// <summary>Ghi chú chung cho phiếu mượn; null nếu không có ghi chú.</summary>
        public string? Notes { get; set; }
    }
}
