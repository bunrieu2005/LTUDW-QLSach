using System;

/// <summary>
/// Đại diện cho một dòng chi tiết trong phiếu mượn, gắn với một bản sao sách cụ thể.
/// Theo thiết kế cơ sở dữ liệu, mỗi dòng lưu hạn trả, thời điểm trả và tình trạng khi trả.
/// Ánh xạ với bảng dbo.LoanItems.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class LoanItem
    {
        /// <summary>Mã định danh duy nhất của dòng chi tiết phiếu mượn.</summary>
        public int LoanItemId { get; set; }

        /// <summary>Mã phiếu mượn chứa dòng chi tiết này.</summary>
        public int LoanId { get; set; }

        /// <summary>Mã bản sao vật lý được mượn.</summary>
        public int BookCopyId { get; set; }

        /// <summary>Thời điểm đến hạn trả bản sao sách.</summary>
        public DateTime DueAt { get; set; }

        /// <summary>Thời điểm bản sao được ghi nhận trả; null khi chưa trả.</summary>
        public DateTime? ReturnedAt { get; set; }

        /// <summary>Trạng thái dòng mượn, ví dụ Borrowed, Returned hoặc Lost.</summary>
        public string ItemStatus { get; set; } = "Borrowed";

        /// <summary>Tình trạng vật lý khi trả, ví dụ New, Good, Fair hoặc Damaged; null nếu chưa ghi nhận.</summary>
        public string? ReturnCondition { get; set; }

        /// <summary>Ghi chú cho dòng mượn sách; null nếu không có ghi chú.</summary>
        public string? Notes { get; set; }
    }
}
