using System;
using System.Collections.Generic;

namespace SLib23T1080001.Models
{
    /// <summary>
    /// Lỗi vi phạm quy tắc nghiệp vụ (ví dụ: thẻ hết hạn, sách không sẵn sàng, vượt số sách được mượn).
    /// Đây là lỗi "có chủ đích", nội dung được hiển thị nguyên văn cho người dùng,
    /// khác với lỗi hệ thống (mất kết nối CSDL, lỗi SQL...).
    /// </summary>
    public class BusinessRuleException : Exception
    {
        /// <summary>Danh sách chi tiết các lỗi (có thể nhiều lỗi cùng lúc, ví dụ nhiều mã vạch không hợp lệ).</summary>
        public IReadOnlyList<string> Errors { get; }

        public BusinessRuleException(string message)
            : base(message)
        {
            Errors = new[] { message };
        }

        public BusinessRuleException(string message, IEnumerable<string> errors)
            : base(message)
        {
            Errors = new List<string>(errors);
        }
    }
}
