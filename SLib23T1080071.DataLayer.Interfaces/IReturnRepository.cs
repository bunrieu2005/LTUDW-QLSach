using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.DataLayer.Interfaces
{
    /// <summary>Truy xuất dữ liệu cho nghiệp vụ TRẢ SÁCH / BÁO MẤT.</summary>
    public interface IReturnRepository
    {
        /// <summary>Danh sách các bản sao đang được mượn (ItemStatus = Borrowed), lọc theo từ khóa và quá hạn, có phân trang (page vượt quá thì lấy trang cuối).</summary>
        Task<ReturnPageDTO> ListBorrowingItemsAsync(string? keyword, bool overdueOnly, int page, int pageSize);

        /// <summary>Tìm lượt mượn đang mở (Borrowed) của bản sao có mã vạch này; null nếu không có.</summary>
        Task<LoanItemRowDTO?> GetBorrowingItemByBarcodeAsync(string barcode);

        /// <summary>
        /// Trả nhiều bản sao trong MỘT transaction (key = LoanItemId, value = tình trạng khi trả).
        /// Nếu có dòng nào không còn ở trạng thái Borrowed thì hủy toàn bộ.
        /// Phiếu mượn tự chuyển sang Completed khi không còn cuốn nào đang mượn.
        /// </summary>
        Task<List<ReturnedItemDTO>> ReturnAsync(IReadOnlyDictionary<int, string> itemConditions);

        /// <summary>
        /// Báo mất một bản sao đang mượn: dòng mượn -> Lost, bản sao -> Lost.
        /// Phiếu mượn tự chuyển sang Completed khi không còn cuốn nào đang mượn.
        /// </summary>
        Task<ReturnedItemDTO> ReportLostAsync(int loanItemId, string? notes);
    }
}
