using System;

/// <summary>
/// Đại diện cho một bản sao vật lý cụ thể của đầu sách trong thư viện.
/// Mỗi bản sao có mã vạch và trạng thái lưu thông riêng.
/// Ánh xạ với bảng dbo.BookCopies.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class BookCopy
    {
        /// <summary>Mã định danh duy nhất của bản sao sách.</summary>
        public int BookCopyId { get; set; }

        /// <summary>Mã đầu sách mà bản sao này thuộc về.</summary>
        public int BookId { get; set; }

        /// <summary>Mã vạch duy nhất dùng để nhận diện bản sao vật lý.</summary>
        public string Barcode { get; set; } = string.Empty;

        /// <summary>Mã vị trí lưu trữ; null nếu bản sao chưa được gán vị trí.</summary>
        public int? LocationId { get; set; }

        /// <summary>Ngày thư viện tiếp nhận hoặc mua bản sao; null nếu chưa có dữ liệu.</summary>
        public DateTime? AcquisitionDate { get; set; }

        /// <summary>Giá mua bản sao; null nếu chưa ghi nhận, đơn vị tiền tệ theo quy ước hệ thống.</summary>
        public decimal? AcquisitionPrice { get; set; }

        /// <summary>Tình trạng vật lý của bản sao, ví dụ New, Good, Fair hoặc Damaged.</summary>
        public string CopyCondition { get; set; } = "Good";

        /// <summary>Trạng thái lưu thông của bản sao, ví dụ Available, OnLoan, Reserved, Lost hoặc Withdrawn.</summary>
        public string CopyStatus { get; set; } = "Available";

        /// <summary>Ghi chú về bản sao; null nếu không có ghi chú.</summary>
        public string? Notes { get; set; }
    }
}
