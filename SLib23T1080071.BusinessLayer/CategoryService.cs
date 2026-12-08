using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{
    public class CategoryService
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository
                ?? throw new Exception("CategoryRepository không được để trống.");
        }

        public async Task<IEnumerable<Category>> ListAsync()
        {
            return await _categoryRepository.ListAsync();
        }

        public async Task<Category> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã thể loại không hợp lệ.");

            var category = await _categoryRepository.GetAsync(id);
            if (category == null)
                throw new Exception("Không tìm thấy thể loại.");

            return category;
        }

        public async Task<int> AddAsync(Category category)
        {
            ValidateCategory(category);

            category.CategoryName = category.CategoryName.Trim();

            return await _categoryRepository.AddAsync(category);
        }

        public async Task<bool> UpdateAsync(Category category)
        {
            ValidateCategory(category);

            if (category.CategoryId <= 0)
                throw new Exception("Mã thể loại không hợp lệ.");

            if (category.ParentCategoryId.HasValue && category.ParentCategoryId.Value == category.CategoryId)
                throw new Exception("Thể loại cha không thể là chính nó.");

            category.CategoryName = category.CategoryName.Trim();

            var existingCategory = await _categoryRepository.GetAsync(category.CategoryId);
            if (existingCategory == null)
                throw new Exception("Không tìm thấy thể loại cần cập nhật.");

            bool result = await _categoryRepository.UpdateAsync(category);
            if (!result)
                throw new Exception("Cập nhật thể loại thất bại.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã thể loại không hợp lệ.");

            var category = await _categoryRepository.GetAsync(id);
            if (category == null)
                throw new Exception("Không tìm thấy thể loại cần xóa.");

            bool inUsed = await _categoryRepository.InUsedAsync(id);
            if (inUsed)
                throw new Exception("Không thể xóa thể loại vì đang có sách tham chiếu hoặc có thể loại con.");

            bool result = await _categoryRepository.DeleteAsync(id);
            if (!result)
                throw new Exception("Xóa thể loại thất bại.");

            return true;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã thể loại không hợp lệ.");

            var category = await _categoryRepository.GetAsync(id);
            if (category == null)
                throw new Exception("Không tìm thấy thể loại.");

            return await _categoryRepository.InUsedAsync(id);
        }

        private static void ValidateCategory(Category category)
        {
            if (category == null)
                throw new Exception("Thông tin thể loại không được để trống.");

            if (string.IsNullOrWhiteSpace(category.CategoryName))
                throw new Exception("Tên thể loại không được để trống.");

            if (category.CategoryName.Trim().Length > 150)
                throw new Exception("Tên thể loại không được vượt quá 150 ký tự.");
        }
    }
}