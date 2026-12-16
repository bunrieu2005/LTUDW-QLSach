using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.DataLayer.Interfaces
{
    /// <summary>Truy xuất dữ liệu cho nghiệp vụ MƯỢN SÁCH (bảng Loans, LoanItems).</summary>
    public interface ILoanRepository
    {
        /// <summary>Lấy thông tin độc giả + loại độc giả theo mã thẻ (chưa gồm danh sách đang mượn).</summary>
        Task<MemberLoanInfoDTO?> GetMemberAsync(string memberCode);

        /// <summary>Các bản sao độc giả đang mượn (ItemStatus = Borrowed).</summary>
        Task<IEnumerable<LoanItemRowDTO>> ListBorrowingByMemberAsync(int memberId);

        /// <summary>Tra cứu các bản sao theo danh sách mã vạch (mã không tồn tại sẽ không có trong kết quả).</summary>
        Task<IEnumerable<CopyForLoanDTO>> GetCopiesByBarcodesAsync(IReadOnlyCollection<string> barcodes);

        /// <summary>
        /// Tìm đầu sách theo tên / tác giả / ISBN / mã vạch để chọn nhanh khi lập phiếu.
        /// Mỗi đầu sách trả về số bản đang sẵn sàng và gợi ý một mã vạch sẵn sàng.
        /// </summary>
        Task<IEnumerable<BookForLoanDTO>> SearchBooksForLoanAsync(string keyword, int limit);

        /// <summary>
        /// Lập phiếu mượn gồm nhiều bản sao trong MỘT transaction.
        /// Khóa dòng độc giả và các bản sao, kiểm tra lại số sách đang mượn và trạng thái bản sao
        /// (phòng trường hợp có người khác vừa thao tác), rồi ghi Loans + LoanItems và đổi bản sao sang OnLoan.
        /// </summary>
        /// <returns>LoanId của phiếu vừa lập.</returns>
        Task<int> CreateLoanAsync(int memberId, int maxActiveLoans, IReadOnlyCollection<int> copyIds,
                                  DateTime dueAt, string? notes);

        /// <summary>Danh sách phiếu mượn có lọc + phân trang.</summary>
        Task<LoanListDTO> ListLoansAsync(string? keyword, string? status, int page, int pageSize);

        /// <summary>Chi tiết một phiếu mượn.</summary>
        Task<LoanDetailDTO?> GetLoanAsync(int loanId);

        /// <summary>
        /// Hủy phiếu mượn lập nhầm: chỉ khi phiếu còn Active và chưa trả cuốn nào.
        /// Các dòng mượn được đóng lại, bản sao trở về Available, phiếu chuyển sang Cancelled.
        /// </summary>
        Task CancelLoanAsync(int loanId, string reason);
    }
}
