using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.Models.DTOs;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.Interfaces
{
    public interface IMemberRepository
    {
        /// <summary>Tìm kiếm, lọc và phân trang danh sách độc giả.</summary>
        Task<(IEnumerable<MemberDTO> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            int? memberTypeId = null,
            bool? isActive = null,
            int page = 1,
            int pageSize = 10);

        /// <summary>Lấy thông tin chi tiết một độc giả kèm tên phân loại.</summary>
        Task<MemberDTO?> GetAsync(int id);

        /// <summary>Kiểm tra trùng mã độc giả.</summary>
        Task<bool> IsCodeExistsAsync(string memberCode, int excludeMemberId = 0);

        /// <summary>Bổ sung độc giả mới.</summary>
        Task<int> AddAsync(Member entity);

        /// <summary>Cập nhật thông tin cơ bản của độc giả (không đổi trạng thái và ngày hết hạn).</summary>
        Task<bool> UpdateInfoAsync(Member entity);

        /// <summary>Khóa hoặc mở khóa tài khoản độc giả.</summary>
        Task<bool> UpdateStatusAsync(int id, string status);

        /// <summary>Gia hạn thẻ độc giả đến ngày mới.</summary>
        Task<bool> ExtendExpirationAsync(int id, DateTime newExpiredAt);

        /// <summary>Xóa độc giả.</summary>
        Task<bool> DeleteAsync(int id);

        /// <summary>Kiểm tra độc giả có đang có phiếu mượn hoặc dữ liệu liên quan hay không.</summary>
        Task<bool> InUsedAsync(int id);
    }
}