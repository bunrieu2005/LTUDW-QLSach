using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize]
    public class LanguageController : Controller
    {
        private readonly LanguageService _languageService;
        private readonly ILogger<LanguageController> _logger;

        public LanguageController(LanguageService languageService, ILogger<LanguageController> logger)
        {
            _languageService = languageService;
            _logger = logger;
        }

        // GET: Language
        public async Task<IActionResult> Index(string? searchTerm)
        {
            try
            {
                var languages = await _languageService.ListAsync();

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();
                    languages = languages.Where(l =>
                        (!string.IsNullOrEmpty(l.LanguageName) && l.LanguageName.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(l.LanguageCode) && l.LanguageCode.ToLower().Contains(searchTerm))
                    );
                }

                return View(languages);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách ngôn ngữ. Từ khóa tìm kiếm: {SearchTerm}", searchTerm);
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return View(Enumerable.Empty<Language>());
            }
        }

        // GET: Language/Create
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung ngôn ngữ mới";
            var model = new Language()
            {
                LanguageId = 0,
                IsActive = true
            };
            return View("Edit", model);
        }

        // GET: Language/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin ngôn ngữ";
                var model = await _languageService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lấy thông tin ngôn ngữ có ID = {LanguageId} để chỉnh sửa.", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin ngôn ngữ. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        // POST: Language/SaveData
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Language data)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(data.LanguageName))
                ModelState.AddModelError(nameof(data.LanguageName), "Tên ngôn ngữ không được để trống");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.LanguageId == 0 ? "Bổ sung ngôn ngữ mới" : "Cập nhật thông tin ngôn ngữ";
                return View("Edit", data);
            }

            // 2. Lưu dữ liệu xuống DB
            try
            {
                if (data.LanguageId == 0)
                {
                    await _languageService.AddAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung ngôn ngữ mới thành công!";
                }
                else
                {
                    await _languageService.UpdateAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thông tin ngôn ngữ thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu dữ liệu ngôn ngữ. LanguageId = {LanguageId}, LanguageName = {LanguageName}", data.LanguageId, data.LanguageName);
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");
                ViewBag.Title = data.LanguageId == 0 ? "Bổ sung ngôn ngữ mới" : "Cập nhật thông tin ngôn ngữ";
                return View("Edit", data);
            }
        }

        // GET & POST: Language/Delete/5
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (HttpMethods.IsPost(Request.Method))
                {
                    await _languageService.DeleteAsync(id);
                    TempData["SuccessMessage"] = "Xóa ngôn ngữ thành công!";
                    return RedirectToAction("Index");
                }

                var model = await _languageService.GetAsync(id);
                if (model == null)
                {
                    return RedirectToAction("Index");
                }

                return View("Delete", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi xóa ngôn ngữ có ID = {LanguageId}", id);
                TempData["ErrorMessage"] = "Không thể xóa ngôn ngữ này (dữ liệu có thể đang được sử dụng ở mục khác hoặc hệ thống đang bận).";
                return RedirectToAction("Index");
            }
        }
    }
}