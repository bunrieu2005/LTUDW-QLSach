using System;

/// <summary>
/// Đại diện cho loại thẻ hoặc nhóm độc giả và các giới hạn mượn sách tương ứng.
/// Ánh xạ với bảng dbo.MemberTypes.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class MemberType
    {
        /// <summary>Mã định danh duy nhất của loại độc giả.</summary>
        public int MemberTypeId { get; set; }

        /// <summary>Tên loại độc giả.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>Số lượt/bản sách được phép mượn đang hoạt động tối đa.</summary>
        public int MaxActiveLoans { get; set; }

        /// <summary>Số ngày được mượn sách theo quy định của loại độc giả.</summary>
        public int LoanPeriodDays { get; set; }

        /// <summary>Số lần gia hạn tối đa được phép.</summary>
        public int MaxRenewals { get; set; }

        /// <summary>Cho biết loại độc giả có đang được sử dụng hay không.</summary>
        public bool IsActive { get; set; }
    }
}
