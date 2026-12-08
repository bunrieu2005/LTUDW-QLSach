using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.DTOs;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{

    public class BookService
    {
        private readonly IBookRepository _bookRepository;

        public BookService(IBookRepository bookRepository)
        {
            _bookRepository = bookRepository;
        }

        public async Task<(IEnumerable<BookDTO> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            int? categoryId = null,
            int? publisherId = null,
            int? languageId = null,
            int page = 1,
            int pageSize = 10)
        {
            return await _bookRepository.SearchAsync(searchTerm, categoryId, publisherId, languageId, page, pageSize);
        }

        public async Task<BookDTO?> GetAsync(int id)
        {
            return await _bookRepository.GetAsync(id);
        }

        public async Task<int> AddAsync(Book entity)
        {
            entity.IsActive = true;
            return await _bookRepository.AddAsync(entity);
        }

        public async Task UpdateFullAsync(Book entity, List<int> selectedAuthorIds, List<int> selectedCategoryIds)
        {
            await _bookRepository.UpdateAsync(entity);
            await _bookRepository.SaveBookAuthorsAsync(entity.BookId, selectedAuthorIds);
            await _bookRepository.SaveBookCategoriesAsync(entity.BookId, selectedCategoryIds);
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            return await _bookRepository.SoftDeleteAsync(id);
        }

        public async Task<List<int>> GetBookAuthorIdsAsync(int bookId)
        {
            return await _bookRepository.GetBookAuthorIdsAsync(bookId);
        }

        public async Task<List<int>> GetBookCategoryIdsAsync(int bookId)
        {
            return await _bookRepository.GetBookCategoryIdsAsync(bookId);
        }
    }
}