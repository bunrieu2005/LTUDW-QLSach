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
    public class CategoryController : Controller
    {
        private readonly CategoryService _categoryService;
        private readonly ILogger<CategoryController> _logger;

        public CategoryController(CategoryService categoryService, ILogger<CategoryController> logger)
        {
            _categoryService = categoryService;
            _logger = logger;
        }

        // GET: Category
        public async Task<IActionResult> Index(string? searchTerm)
        {
            try
            {
                var categories = await _categoryService.ListAsync();

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();
                    categories = categories.Where(c =>
                        (!string.IsNullOrEmpty(c.CategoryName) && c.CategoryName.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(c.Description) && c.Description.ToLower().Contains(searchTerm))
                    );
                }

                return View(categories);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách phân loại sách. Từ khóa tìm kiếm: {SearchTerm}", searchTerm);
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return View(Enumerable.Empty<Category>());
            }
        }

        // GET: Category/Create
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung phân loại sách mới";
            var model = new Category()
            {
                CategoryId = 0,
                IsActive = true
            };
            return View("Edit", model);
        }

        // GET: Category/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin phân loại sách";
                var model = await _categoryService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lấy thông tin phân loại sách có ID = {CategoryId} để chỉnh sửa.", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin phân loại sách. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        // POST: Category/SaveData
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Category data)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(data.CategoryName))
                ModelState.AddModelError(nameof(data.CategoryName), "Tên phân loại sách không được để trống");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.CategoryId == 0 ? "Bổ sung phân loại sách mới" : "Cập nhật thông tin phân loại sách";
                return View("Edit", data);
            }

            // 2. Lưu dữ liệu xuống DB
            try
            {
                if (data.CategoryId == 0)
                {
                    await _categoryService.AddAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung phân loại sách mới thành công!";
                }
                else
                {
                    await _categoryService.UpdateAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thông tin phân loại sách thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu dữ liệu phân loại sách. CategoryId = {CategoryId}, CategoryName = {CategoryName}", data.CategoryId, data.CategoryName);
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");
                ViewBag.Title = data.CategoryId == 0 ? "Bổ sung phân loại sách mới" : "Cập nhật thông tin phân loại sách";
                return View("Edit", data);
            }
        }

        // GET & POST: Category/Delete/5
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (HttpMethods.IsPost(Request.Method))
                {
                    await _categoryService.DeleteAsync(id);
                    TempData["SuccessMessage"] = "Xóa phân loại sách thành công!";
                    return RedirectToAction("Index");
                }

                var model = await _categoryService.GetAsync(id);
                if (model == null)
                {
                    return RedirectToAction("Index");
                }

                return View("Delete", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi xóa phân loại sách có ID = {CategoryId}", id);
                TempData["ErrorMessage"] = "Không thể xóa phân loại sách này (dữ liệu có thể đang được sử dụng ở mục khác hoặc hệ thống đang bận).";
                return RedirectToAction("Index");
            }
        }
    }
}