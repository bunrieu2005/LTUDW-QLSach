using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{
    public class AuthorService
    {
        private readonly IAuthorRepository _authorRepository;

        public AuthorService(IAuthorRepository authorRepository)
        {
            _authorRepository = authorRepository
                ?? throw new Exception("AuthorRepository không được để trống.");
        }

        /// <summary>
        /// Lấy danh sách tất cả tác giả.
        /// </summary>
        public async Task<IEnumerable<Author>> ListAsync()
        {
            return await _authorRepository.ListAsync();
        }

        /// <summary>
        /// Lấy thông tin tác giả theo mã.
        /// </summary>
        public async Task<Author> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã tác giả không hợp lệ.");

            var author = await _authorRepository.GetAsync(id);

            if (author == null)
                throw new Exception("Không tìm thấy tác giả.");

            return author;
        }

        /// <summary>
        /// Thêm một tác giả mới.
        /// </summary>
        public async Task<int> AddAsync(Author author)
        {
            ValidateAuthor(author);

            author.AuthorName = author.AuthorName.Trim();

            if (author.BirthDate.HasValue &&
                author.DeathDate.HasValue &&
                author.DeathDate.Value < author.BirthDate.Value)
            {
                throw new Exception(
                    "Ngày mất không được trước ngày sinh.");
            }

            return await _authorRepository.AddAsync(author);
        }

        /// <summary>
        /// Cập nhật thông tin tác giả.
        /// </summary>
        public async Task<bool> UpdateAsync(Author author)
        {
            ValidateAuthor(author);

            if (author.AuthorId <= 0)
                throw new Exception("Mã tác giả không hợp lệ.");

            author.AuthorName = author.AuthorName.Trim();

            if (author.BirthDate.HasValue &&
                author.DeathDate.HasValue &&
                author.DeathDate.Value < author.BirthDate.Value)
            {
                throw new Exception(
                    "Ngày mất không được trước ngày sinh.");
            }

            var existingAuthor =
                await _authorRepository.GetAsync(author.AuthorId);

            if (existingAuthor == null)
                throw new Exception("Không tìm thấy tác giả cần cập nhật.");

            bool result = await _authorRepository.UpdateAsync(author);

            if (!result)
                throw new Exception("Cập nhật tác giả thất bại.");

            return true;
        }

        /// <summary>
        /// Xóa tác giả theo mã.
        /// Không cho phép xóa tác giả đang được sách tham chiếu.
        /// </summary>
        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã tác giả không hợp lệ.");

            var author = await _authorRepository.GetAsync(id);

            if (author == null)
                throw new Exception("Không tìm thấy tác giả cần xóa.");

            bool inUsed = await _authorRepository.InUsedAsync(id);

            if (inUsed)
            {
                throw new Exception(
                    "Không thể xóa tác giả vì đang được sử dụng trong sách.");
            }

            bool result = await _authorRepository.DeleteAsync(id);

            if (!result)
                throw new Exception("Xóa tác giả thất bại.");

            return true;
        }

        /// <summary>
        /// Kiểm tra tác giả có đang được sử dụng hay không.
        /// </summary>
        public async Task<bool> InUsedAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã tác giả không hợp lệ.");

            var author = await _authorRepository.GetAsync(id);

            if (author == null)
                throw new Exception("Không tìm thấy tác giả.");

            return await _authorRepository.InUsedAsync(id);
        }

        /// <summary>
        /// Kiểm tra dữ liệu tác giả trước khi thêm hoặc cập nhật.
        /// </summary>
        private static void ValidateAuthor(Author author)
        {
            if (author == null)
                throw new Exception("Thông tin tác giả không được để trống.");

            if (string.IsNullOrWhiteSpace(author.AuthorName))
                throw new Exception("Tên tác giả không được để trống.");

            if (author.AuthorName.Trim().Length > 200)
                throw new Exception("Tên tác giả không được vượt quá 200 ký tự.");

            if (author.BirthDate.HasValue &&
                author.BirthDate.Value.Date > DateTime.Today)
            {
                throw new Exception("Ngày sinh không được ở tương lai.");
            }

            if (author.DeathDate.HasValue &&
                author.DeathDate.Value.Date > DateTime.Today)
            {
                throw new Exception("Ngày mất không được ở tương lai.");
            }
        }
    }
}