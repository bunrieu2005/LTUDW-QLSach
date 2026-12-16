using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.DataLayer.Interfaces
{
    public interface IBookCopyRepository
    {
        Task<string?> GetBookTitleAsync(int bookId);
        Task<IEnumerable<BookCopyRowDTO>> ListByBookAsync(int bookId);
        Task<IEnumerable<LocationOptionDTO>> ListLocationsAsync();
        Task AddAsync(BookCopyInputDTO input);
        Task<BookCopyBulkResultDTO> AddManyAsync(BookCopyInputDTO input, IReadOnlyCollection<string> barcodes);
        Task DeleteAsync(int copyId);
        Task<BookCopyBulkResultDTO> DeleteManyAsync(int bookId, IReadOnlyCollection<int> copyIds);
        Task SetStatusAsync(int copyId, string status);
    }
}