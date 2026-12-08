using System;

/// <summary>
/// Đại diện cho độc giả đăng ký sử dụng dịch vụ thư viện.
/// Ánh xạ với bảng dbo.Members.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class Member
    {
        /// <summary>Mã định danh duy nhất của độc giả.</summary>
        public int MemberId { get; set; }

        /// <summary>Mã độc giả duy nhất dùng để tra cứu thẻ hoặc hồ sơ.</summary>
        public string MemberCode { get; set; } = string.Empty;

        /// <summary>Mã loại độc giả, tham chiếu đến MemberType.</summary>
        public int MemberTypeId { get; set; }

        /// <summary>Họ và tên đầy đủ của độc giả.</summary>
        public string FullName { get; set; } = string.Empty;

        /// <summary>Ngày sinh của độc giả; null nếu chưa có thông tin.</summary>
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Giới tính theo giá trị được cơ sở dữ liệu cho phép; null nếu chưa cung cấp.</summary>
        public string? Gender { get; set; }

        /// <summary>Địa chỉ email; null nếu chưa cung cấp.</summary>
        public string? Email { get; set; }

        /// <summary>Số điện thoại; null nếu chưa cung cấp.</summary>
        public string? Phone { get; set; }

        /// <summary>Địa chỉ liên hệ; null nếu chưa cung cấp.</summary>
        public string? Address { get; set; }

        /// <summary>Tên cơ quan, trường học hoặc tổ chức liên quan; null nếu không áp dụng.</summary>
        public string? Organization { get; set; }

        /// <summary>Thời điểm đăng ký độc giả.</summary>
        public DateTime RegisteredAt { get; set; }

        /// <summary>Ngày hết hạn thẻ; null nếu chưa đặt ngày hết hạn.</summary>
        public DateTime? ExpiredAt { get; set; }

        /// <summary>Trạng thái độc giả, ví dụ Active, Suspended, Expired hoặc Closed.</summary>
        public string MemberStatus { get; set; } = "Active";

        /// <summary>Ghi chú về độc giả; null nếu không có ghi chú.</summary>
        public string? Notes { get; set; }
    }
}
