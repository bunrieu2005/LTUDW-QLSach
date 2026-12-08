using System;

/// <summary>
/// Đại diện cho quan hệ giữa một đầu sách và một tác giả.
/// Khóa chính gồm BookId và AuthorId; ánh xạ với bảng dbo.BookAuthors.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class BookAuthor
    {
        /// <summary>Mã đầu sách trong quan hệ sách - tác giả.</summary>
        public int BookId { get; set; }

        /// <summary>Mã tác giả trong quan hệ sách - tác giả.</summary>
        public int AuthorId { get; set; }

        /// <summary>Thứ tự tên tác giả được trình bày; giá trị phải lớn hơn 0.</summary>
        public short AuthorOrder { get; set; }

        /// <summary>Vai trò hoặc phần đóng góp của tác giả; null nếu chưa xác định.</summary>
        public string? Contribution { get; set; }
    }
}
