using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{
    public class LanguageService
    {
        private readonly ILanguageRepository _languageRepository;

        public LanguageService(ILanguageRepository languageRepository)
        {
            _languageRepository = languageRepository
                ?? throw new Exception("LanguageRepository không được để trống.");
        }

        public async Task<IEnumerable<Language>> ListAsync()
        {
            return await _languageRepository.ListAsync();
        }

        public async Task<Language> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã ngôn ngữ không hợp lệ.");

            var language = await _languageRepository.GetAsync(id);
            if (language == null)
                throw new Exception("Không tìm thấy ngôn ngữ.");

            return language;
        }

        public async Task<int> AddAsync(Language language)
        {
            ValidateLanguage(language);

            language.LanguageCode = language.LanguageCode.Trim();
            language.LanguageName = language.LanguageName.Trim();

            return await _languageRepository.AddAsync(language);
        }

        public async Task<bool> UpdateAsync(Language language)
        {
            ValidateLanguage(language);

            if (language.LanguageId <= 0)
                throw new Exception("Mã ngôn ngữ không hợp lệ.");

            language.LanguageCode = language.LanguageCode.Trim();
            language.LanguageName = language.LanguageName.Trim();

            var existingLanguage = await _languageRepository.GetAsync(language.LanguageId);
            if (existingLanguage == null)
                throw new Exception("Không tìm thấy ngôn ngữ cần cập nhật.");

            bool result = await _languageRepository.UpdateAsync(language);
            if (!result)
                throw new Exception("Cập nhật ngôn ngữ thất bại.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã ngôn ngữ không hợp lệ.");

            var language = await _languageRepository.GetAsync(id);
            if (language == null)
                throw new Exception("Không tìm thấy ngôn ngữ cần xóa.");

            bool inUsed = await _languageRepository.InUsedAsync(id);
            if (inUsed)
                throw new Exception("Không thể xóa ngôn ngữ vì đang được sử dụng trong sách.");

            bool result = await _languageRepository.DeleteAsync(id);
            if (!result)
                throw new Exception("Xóa ngôn ngữ thất bại.");

            return true;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã ngôn ngữ không hợp lệ.");

            var language = await _languageRepository.GetAsync(id);
            if (language == null)
                throw new Exception("Không tìm thấy ngôn ngữ.");

            return await _languageRepository.InUsedAsync(id);
        }

        private static void ValidateLanguage(Language language)
        {
            if (language == null)
                throw new Exception("Thông tin ngôn ngữ không được để trống.");

            if (string.IsNullOrWhiteSpace(language.LanguageCode))
                throw new Exception("Mã ngôn ngữ không được để trống.");

            if (language.LanguageCode.Trim().Length > 10)
                throw new Exception("Mã ngôn ngữ không được vượt quá 10 ký tự.");

            if (string.IsNullOrWhiteSpace(language.LanguageName))
                throw new Exception("Tên ngôn ngữ không được để trống.");

            if (language.LanguageName.Trim().Length > 100)
                throw new Exception("Tên ngôn ngữ không được vượt quá 100 ký tự.");
        }
    }
}