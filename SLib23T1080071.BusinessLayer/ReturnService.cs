using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.BusinessLayer
{
    /// <summary>
    /// Nghiệp vụ TRẢ SÁCH và BÁO MẤT.
    /// Quy tắc:
    ///   T1. Chỉ trả/báo mất được dòng mượn đang ở trạng thái Đang mượn (Borrowed).
    ///   T2. Khi trả phải ghi nhận tình trạng sách (Mới/Tốt/Khá/Hư hỏng); tình trạng này cập nhật vào bản sao.
    ///   T3. Trả xong: bản sao về Sẵn sàng (Available); báo mất: bản sao chuyển sang Đã mất (Lost).
    ///   T4. Phiếu mượn tự chuyển Hoàn tất (Completed) khi không còn cuốn nào đang mượn.
    ///   T5. Trả sau hạn vẫn được nhận, hệ thống báo số ngày trễ.
    /// </summary>
    public class ReturnService
    {
        public static readonly string[] Conditions = { "New", "Good", "Fair", "Damaged" };
        public const int PageSize = 10;
        public const int SearchLimit = 50;
        public const int MaxItemsPerReturn = 200;
        public const int MaxLostNotesLength = 300;

        private readonly IReturnRepository _repository;

        public ReturnService(IReturnRepository repository)
        {
            _repository = repository;
        }

        /// <summary>Một trang danh sách sách đang mượn (lọc theo từ khóa, quá hạn).</summary>
        public Task<ReturnPageDTO> GetPageAsync(string? keyword, bool overdueOnly, int page) =>
            _repository.ListBorrowingItemsAsync(keyword?.Trim(), overdueOnly, page, PageSize);

        /// <summary>
        /// Tìm các cuốn đang mượn để đưa vào bảng trả (theo độc giả, mã phiếu, tên sách, mã vạch).
        /// Total là tổng số cuốn khớp, có thể nhiều hơn số cuốn trả về (SearchLimit).
        /// Exact = true khi từ khóa là đúng mã vạch của một cuốn đang mượn; cuốn đó đứng đầu danh sách.
        /// </summary>
        public async Task<(bool Exact, int Total, List<LoanItemRowDTO> Items)> SearchBorrowingAsync(string? keyword)
        {
            keyword = keyword?.Trim();
            if (string.IsNullOrEmpty(keyword)) return (false, 0, new List<LoanItemRowDTO>());

            var exact = await _repository.GetBorrowingItemByBarcodeAsync(keyword);
            var found = await _repository.ListBorrowingItemsAsync(keyword, false, 1, SearchLimit);
            var items = found.Items;
            if (exact != null)
            {
                items.RemoveAll(x => x.LoanItemId == exact.LoanItemId);
                items.Insert(0, exact);
            }
            return (exact != null, found.TotalCount, items);
        }

        /// <summary>Trả một hoặc nhiều cuốn trong một lần xác nhận; mỗi cuốn có tình trạng riêng (mặc định Tốt).</summary>
        public Task<List<ReturnedItemDTO>> ReturnAsync(int[]? loanItemIds, IDictionary<int, string>? conditions)
        {
            var ids = (loanItemIds ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToList();
            if (ids.Count == 0)
                throw new BusinessRuleException("Vui lòng chọn ít nhất một cuốn sách để trả.");
            if (ids.Count > MaxItemsPerReturn)
                throw new BusinessRuleException($"Mỗi lần chỉ được trả tối đa {MaxItemsPerReturn} cuốn.");

            var map = new Dictionary<int, string>();
            foreach (var id in ids)
            {
                string condition = conditions != null && conditions.TryGetValue(id, out var c) ? c : "Good";
                ValidateCondition(condition);
                map[id] = condition;
            }

            return _repository.ReturnAsync(map);
        }

        /// <summary>Báo mất một cuốn đang mượn.</summary>
        public Task<ReturnedItemDTO> ReportLostAsync(int loanItemId, string? notes)
        {
            if (loanItemId <= 0)
                throw new BusinessRuleException("Lượt mượn không hợp lệ.");

            notes = string.IsNullOrWhiteSpace(notes) ? "Độc giả báo mất sách." : notes.Trim();
            if (notes.Length > MaxLostNotesLength)
                throw new BusinessRuleException($"Ghi chú báo mất không được vượt quá {MaxLostNotesLength} ký tự.");

            return _repository.ReportLostAsync(loanItemId, notes);
        }

        private static void ValidateCondition(string? condition)
        {
            if (condition == null || !Conditions.Contains(condition))
                throw new BusinessRuleException("Tình trạng sách khi trả không hợp lệ.");
        }
    }
}
