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
        public const int MaxItemsPerReturn = 200;
        public const int MaxLostNotesLength = 300;

        private readonly IReturnRepository _repository;

        public ReturnService(IReturnRepository repository)
        {
            _repository = repository;
        }

        public async Task<ReturnPageDTO> GetPageAsync(string? keyword, bool overdueOnly)
        {
            keyword = keyword?.Trim();
            return new ReturnPageDTO
            {
                Keyword = keyword,
                OverdueOnly = overdueOnly,
                Items = (await _repository.ListBorrowingItemsAsync(keyword, overdueOnly)).ToList()
            };
        }

        /// <summary>Trả nhanh một cuốn bằng cách quét/nhập mã vạch.</summary>
        public async Task<List<ReturnedItemDTO>> ReturnByBarcodeAsync(string? barcode, string? condition)
        {
            if (string.IsNullOrWhiteSpace(barcode))
                throw new BusinessRuleException("Vui lòng nhập mã vạch sách cần trả.");
            ValidateCondition(condition);

            var item = await _repository.GetBorrowingItemByBarcodeAsync(barcode.Trim())
                       ?? throw new BusinessRuleException(
                           $"Mã vạch \"{barcode.Trim()}\" không có lượt mượn nào đang mở (chưa được mượn, đã trả rồi, hoặc không tồn tại).");

            return await _repository.ReturnAsync(new Dictionary<int, string> { [item.LoanItemId] = condition! });
        }

        /// <summary>Trả nhiều cuốn cùng lúc; mỗi cuốn có tình trạng riêng (mặc định Tốt).</summary>
        public Task<List<ReturnedItemDTO>> ReturnManyAsync(int[]? loanItemIds, IDictionary<int, string>? conditions)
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
