using System;

/// <summary>
/// Đại diện cho nhà xuất bản trong hệ thống quản lý thư viện.
/// Ánh xạ với bảng dbo.Publishers trong cơ sở dữ liệu.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class Publisher
    {
        /// <summary>Mã định danh duy nhất của nhà xuất bản.</summary>
        public int PublisherId { get; set; }

        /// <summary>Tên nhà xuất bản.</summary>
        public string PublisherName { get; set; } = string.Empty;

        /// <summary>Địa chỉ của nhà xuất bản; null nếu chưa có thông tin.</summary>
        public string? Address { get; set; }

        /// <summary>Số điện thoại liên hệ; null nếu chưa có thông tin.</summary>
        public string? Phone { get; set; }

        /// <summary>Địa chỉ email liên hệ; null nếu chưa có thông tin.</summary>
        public string? Email { get; set; }

        /// <summary>Địa chỉ website; null nếu chưa có thông tin.</summary>
        public string? Website { get; set; }

        /// <summary>Cho biết nhà xuất bản có đang được sử dụng hay không.</summary>
        public bool IsActive { get; set; }

        /// <summary>Thời điểm tạo bản ghi nhà xuất bản.</summary>
        public DateTime CreatedAt { get; set; }
    }
}
