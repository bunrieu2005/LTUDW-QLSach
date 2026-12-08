using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.Models.DTOs;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.Interfaces
{
    public interface IBookRepository
    {
        Task<List<int>> GetBookAuthorIdsAsync(int bookId);
        Task<List<int>> GetBookCategoryIdsAsync(int bookId);
        Task SaveBookAuthorsAsync(int bookId, List<int> authorIds);
        Task SaveBookCategoriesAsync(int bookId, List<int> categoryIds);
        /// <summary>Tìm kiếm, lọc đa tiêu chí và phân trang danh sách đầu sách.</summary>
        Task<(IEnumerable<BookDTO> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            int? categoryId = null,
            int? publisherId = null,
            int? languageId = null,
            int page = 1,
            int pageSize = 10);

        /// <summary>Lấy thông tin chi tiết một đầu sách kèm NXB, Ngôn ngữ, Tác giả, Phân loại.</summary>
        Task<BookDTO?> GetAsync(int id);

        /// <summary>Bổ sung đầu sách mới (các thông tin cơ bản).</summary>
        Task<int> AddAsync(Book entity);

        /// <summary>Cập nhật đầy đủ thông tin đầu sách.</summary>
        Task<bool> UpdateAsync(Book entity);

        /// <summary>Xóa mềm đầu sách (cập nhật IsActive = false).</summary>
        Task<bool> SoftDeleteAsync(int id);
    }
}