using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.Models.DTOs
{
    public class BookDTO : Book
    {
        /// <summary>Tên nhà xuất bản (lấy từ dbo.Publishers).</summary>
        public string? PublisherName { get; set; }

        /// <summary>Tên ngôn ngữ (lấy từ dbo.Languages).</summary>
        public string? LanguageName { get; set; }

        /// <summary>Danh sách tên tác giả phân cách bởi dấu phẩy.</summary>
        public string? AuthorNames { get; set; }

        /// <summary>Danh sách tên phân loại phân cách bởi dấu phẩy.</summary>
        public string? CategoryNames { get; set; }

        /// <summary>Tổng số bản sao vật lý (BookCopies) thuộc đầu sách này.</summary>
        public int CopyCount { get; set; }
    }
}