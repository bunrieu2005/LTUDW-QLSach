using System;

/// <summary>
/// Đại diện cho quan hệ giữa đầu sách và thể loại.
/// Khóa chính gồm BookId và CategoryId; ánh xạ với bảng dbo.BookCategories.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class BookCategory
    {
        /// <summary>Mã đầu sách được gán thể loại.</summary>
        public int BookId { get; set; }

        /// <summary>Mã thể loại được gán cho đầu sách.</summary>
        public int CategoryId { get; set; }
    }
}
