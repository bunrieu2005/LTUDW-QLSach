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
            if (input == null || input.BookId <= 0)
                throw new Exception("Sách không hợp lệ.");

            input.Barcode = (input.Barcode ?? "").Trim();
            if (input.Barcode.Length == 0)
                throw new Exception("Vui lòng nhập mã vạch.");
            if (input.Barcode.Length > 50)
                throw new Exception("Mã vạch không được vượt quá 50 ký tự.");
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

            await _repository.AddAsync(input);
        }

        public Task DeleteAsync(int copyId)
        {
            if (copyId <= 0) throw new Exception("Bản sao không hợp lệ.");
            return _repository.DeleteAsync(copyId);
        }

        public Task SetStatusAsync(int copyId, string status)
        {
            if (copyId <= 0 || !SettableStatuses.Contains(status))
                throw new Exception("Trạng thái không hợp lệ.");
            return _repository.SetStatusAsync(copyId, status);
        }
    }
}