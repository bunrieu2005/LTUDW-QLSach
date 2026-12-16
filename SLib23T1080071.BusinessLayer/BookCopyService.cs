using System;
using System.Linq;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.BusinessLayer
{
    public class BookCopyService
    {
        private static readonly string[] Conditions = { "New", "Good", "Fair", "Damaged" };
        private static readonly string[] SettableStatuses = { "Available", "Withdrawn", "Lost" };

        /// <summary>Độ dài tối đa của mã vạch (theo cột BookCopies.Barcode).</summary>
        public const int MaxBarcodeLength = 50;

        /// <summary>Số bản sao tối đa trong một lần thêm hàng loạt.</summary>
        public const int MaxBulkItems = 500;

        /// <summary>
        /// Số bản sao tối đa trong một lần xóa hàng loạt.
        /// Giữ dưới 1024 vì ASP.NET Core mặc định chỉ nhận tối đa 1024 giá trị trong một form.
        /// </summary>
        public const int MaxBulkDeleteItems = 1000;

        private readonly IBookCopyRepository _repository;

        public BookCopyService(IBookCopyRepository repository)
        {
            _repository = repository;
        }

        public async Task<BookCopyPageDTO?> GetPageAsync(int bookId)
        {
            if (bookId <= 0) return null;
            var title = await _repository.GetBookTitleAsync(bookId);
            if (title == null) return null;

            return new BookCopyPageDTO
            {
                BookId = bookId,
                BookTitle = title,
                Copies = (await _repository.ListByBookAsync(bookId)).ToList(),
                Locations = (await _repository.ListLocationsAsync()).ToList()
            };
        }

        public async Task AddAsync(BookCopyInputDTO input)
        {
            if (input == null) throw new Exception("Sách không hợp lệ.");

            input.Barcode = (input.Barcode ?? "").Trim();
            if (input.Barcode.Length == 0)
                throw new Exception("Vui lòng nhập mã vạch.");
            if (input.Barcode.Length > MaxBarcodeLength)
                throw new Exception($"Mã vạch không được vượt quá {MaxBarcodeLength} ký tự.");

            await ValidateCommonAsync(input);
            await _repository.AddAsync(input);
        }

        /// <summary>
        /// Thêm nhiều bản sao cùng lúc. Các mã vạch cách nhau bởi xuống dòng, dấu phẩy hoặc chấm phẩy;
        /// mọi bản sao dùng chung vị trí, ngày nhập, giá nhập, tình trạng và ghi chú.
        /// Mã vạch đã tồn tại sẽ được bỏ qua và trả về trong Skipped.
        /// </summary>
        public async Task<BookCopyBulkResultDTO> AddManyAsync(BookCopyInputDTO input, string? barcodesText)
        {
            if (input == null) throw new Exception("Sách không hợp lệ.");

            var barcodes = (barcodesText ?? "")
                .Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (barcodes.Count == 0)
                throw new Exception("Vui lòng nhập ít nhất một mã vạch.");
            if (barcodes.Count > MaxBulkItems)
                throw new Exception($"Mỗi lần chỉ được thêm tối đa {MaxBulkItems} bản sao.");

            var tooLong = barcodes.Where(b => b.Length > MaxBarcodeLength).ToList();
            if (tooLong.Count > 0)
                throw new Exception($"Mã vạch vượt quá {MaxBarcodeLength} ký tự: {string.Join(", ", tooLong.Take(5))}");

            await ValidateCommonAsync(input);
            return await _repository.AddManyAsync(input, barcodes);
        }

        public Task DeleteAsync(int copyId)
        {
            if (copyId <= 0) throw new Exception("Bản sao không hợp lệ.");
            return _repository.DeleteAsync(copyId);
        }

        /// <summary>
        /// Xóa nhiều bản sao của một đầu sách. Bản sao đang mượn hoặc đã có lịch sử mượn
        /// sẽ không bị xóa và được trả về trong Skipped.
        /// </summary>
        public Task<BookCopyBulkResultDTO> DeleteManyAsync(int bookId, int[]? copyIds)
        {
            if (bookId <= 0) throw new Exception("Sách không hợp lệ.");

            var ids = (copyIds ?? Array.Empty<int>()).Where(id => id > 0).Distinct().ToList();
            if (ids.Count == 0)
                throw new Exception("Vui lòng chọn ít nhất một bản sao để xóa.");
            if (ids.Count > MaxBulkDeleteItems)
                throw new Exception($"Mỗi lần chỉ được xóa tối đa {MaxBulkDeleteItems} bản sao.");

            return _repository.DeleteManyAsync(bookId, ids);
        }

        /// <summary>Kiểm tra và chuẩn hóa các thông tin dùng chung khi thêm bản sao.</summary>
        private async Task ValidateCommonAsync(BookCopyInputDTO input)
        {
            if (input.BookId <= 0)
                throw new Exception("Sách không hợp lệ.");
            if (!Conditions.Contains(input.CopyCondition))
                throw new Exception("Tình trạng sách không hợp lệ.");
            if (input.AcquisitionPrice < 0)
                throw new Exception("Giá nhập không được âm.");
            if (input.AcquisitionDate > DateTime.Today)
                throw new Exception("Ngày nhập không được ở tương lai.");

            input.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
            if (input.Notes != null && input.Notes.Length > 500)
                throw new Exception("Ghi chú không được vượt quá 500 ký tự.");

            if (await _repository.GetBookTitleAsync(input.BookId) == null)
                throw new Exception("Không tìm thấy sách.");
        }

        public Task SetStatusAsync(int copyId, string status)
        {
            if (copyId <= 0 || !SettableStatuses.Contains(status))
                throw new Exception("Trạng thái không hợp lệ.");
            return _repository.SetStatusAsync(copyId, status);
        }
    }
}