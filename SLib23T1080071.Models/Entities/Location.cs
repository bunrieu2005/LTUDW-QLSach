using System;

/// <summary>
/// Đại diện cho vị trí lưu trữ sách trong thư viện.
/// Ánh xạ với bảng dbo.Locations.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class Location
    {
        /// <summary>Mã định danh duy nhất của vị trí lưu trữ.</summary>
        public int LocationId { get; set; }

        /// <summary>Mã vị trí dùng để tra cứu hoặc nhận diện vị trí.</summary>
        public string LocationCode { get; set; } = string.Empty;

        /// <summary>Tên gọi của vị trí lưu trữ.</summary>
        public string LocationName { get; set; } = string.Empty;

        /// <summary>Tầng đặt vị trí lưu trữ; null nếu không áp dụng hoặc chưa có dữ liệu.</summary>
        public string? Floor { get; set; }

        /// <summary>Phòng đặt vị trí lưu trữ; null nếu không áp dụng hoặc chưa có dữ liệu.</summary>
        public string? Room { get; set; }

        /// <summary>Kệ sách; null nếu chưa xác định.</summary>
        public string? Shelf { get; set; }

        /// <summary>Mô tả thêm về vị trí; null nếu không có.</summary>
        public string? Description { get; set; }

        /// <summary>Cho biết vị trí có đang được sử dụng hay không.</summary>
        public bool IsActive { get; set; }
    }
}
