using System;

/// <summary>
/// Đại diện cho ngôn ngữ của sách.
/// Ánh xạ với bảng dbo.Languages.
/// </summary>
namespace SLib23T1080001.Models.Entities
{
    public class Language
    {
        /// <summary>Mã định danh duy nhất của ngôn ngữ.</summary>
        public int LanguageId { get; set; }

        /// <summary>Mã ngôn ngữ, ví dụ mã viết tắt theo quy ước của hệ thống.</summary>
        public string LanguageCode { get; set; } = string.Empty;

        /// <summary>Tên ngôn ngữ.</summary>
        public string LanguageName { get; set; } = string.Empty;

        /// <summary>Cho biết ngôn ngữ có đang được sử dụng hay không.</summary>
        public bool IsActive { get; set; }
    }
}
