using System;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.Models.DTOs
{
    public class MemberDTO : Member
    {
        /// <summary>Tên phân loại độc giả (lấy từ bảng dbo.MemberTypes).</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Thuộc tính tiện ích ánh xạ trạng thái bool từ MemberStatus ("Active" = true).</summary>
        public bool IsActive => string.Equals(MemberStatus, "Active", StringComparison.OrdinalIgnoreCase);
    }
}