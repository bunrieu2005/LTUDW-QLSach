using System;

/// <summary>
/// Đại diện cho tác giả của sách trong hệ thống thư viện.
/// Ánh xạ với bảng dbo.Authors.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class Author
    {
        /// <summary>Mã định danh duy nhất của tác giả.</summary>
        public int AuthorId { get; set; }

        /// <summary>Họ tên tác giả.</summary>
        public string AuthorName { get; set; } = string.Empty;

        /// <summary>Tiểu sử tác giả; null nếu chưa được cung cấp.</summary>
        public string? Biography { get; set; }

        /// <summary>Ngày sinh của tác giả; null nếu chưa rõ.</summary>
        public DateTime? BirthDate { get; set; }

        /// <summary>Ngày mất của tác giả; null nếu chưa rõ hoặc tác giả còn sống.</summary>
        public DateTime? DeathDate { get; set; }

        /// <summary>Cho biết tác giả có đang được sử dụng hay không.</summary>
        public bool IsActive { get; set; }
    }
}
