using System;

/// <summary>
/// Đại diện cho đầu sách trong danh mục thư viện.
/// Lớp này mô tả thông tin chung của một đầu sách, không phải từng bản sao vật lý.
/// Ánh xạ với bảng dbo.Books.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class Book
    {
        /// <summary>Mã định danh duy nhất của đầu sách.</summary>
        public int BookId { get; set; }

        /// <summary>Mã ISBN của sách; null nếu chưa được cấp hoặc chưa có dữ liệu.</summary>
        public string? ISBN { get; set; }

        /// <summary>Tên chính của sách.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Phụ đề của sách; null nếu không có.</summary>
        public string? Subtitle { get; set; }

        /// <summary>Mã nhà xuất bản; null nếu chưa xác định nhà xuất bản.</summary>
        public int? PublisherId { get; set; }

        /// <summary>Mã ngôn ngữ của sách; null nếu chưa xác định ngôn ngữ.</summary>
        public int? LanguageId { get; set; }

        /// <summary>Năm xuất bản; null nếu chưa có thông tin.</summary>
        public short? PublicationYear { get; set; }

        /// <summary>Thông tin lần xuất bản hoặc ấn bản; null nếu chưa có.</summary>
        public string? Edition { get; set; }

        /// <summary>Nội dung mô tả sách; null nếu chưa có mô tả.</summary>
        public string? Description { get; set; }

        /// <summary>Số trang của sách; null nếu chưa xác định.</summary>
        public int? PageCount { get; set; }

        /// <summary>Đường dẫn đến ảnh bìa; null nếu chưa có ảnh.</summary>
        public string? CoverImagePath { get; set; }

        /// <summary>Cho biết đầu sách có đang được sử dụng hay không.</summary>
        public bool IsActive { get; set; }

        /// <summary>Thời điểm tạo bản ghi đầu sách.</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Thời điểm cập nhật thông tin gần nhất; null nếu chưa cập nhật.</summary>
        public DateTime? UpdatedAt { get; set; }
    }
}
